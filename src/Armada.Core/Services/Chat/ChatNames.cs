namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat.Slack;
    using SyslogLogging;

    /// <summary>
    /// Names people of a chat service, which Slack sends only as ids. Linked accounts keep their name, read again once a day; the
    /// names of others are remembered for a day. A name says who is shown and never who somebody is: that is the id.
    /// </summary>
    public sealed class ChatNames
    {
        /// <summary>
        /// How long a name counts as known.
        /// </summary>
        public static readonly TimeSpan KnownFor = TimeSpan.FromHours(24);

        /// <summary>
        /// How long a name that was not found is not asked for again.
        /// </summary>
        public static readonly TimeSpan MissedFor = TimeSpan.FromMinutes(10);

        private const string _Header = "[ChatNames] ";
        private const int _MaxNameLength = 80;
        private const int _MaxInText = 10;
        private const int _MaxKept = 5000;
        private const int _Batch = 20;
        private static readonly Regex _Account = new Regex("@([UW][A-Z0-9]{2,20})\\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private readonly ConcurrentDictionary<string, ChatName> _Known = new ConcurrentDictionary<string, ChatName>(StringComparer.Ordinal);
        private readonly DatabaseDriver _Database;
        private readonly ChatPeopleService _People;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="people">Told when a linked account has another name.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than the clock is null.</exception>
        public ChatNames(DatabaseDriver database, ChatPeopleService people, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Put names in a message: of who wrote it, and of the accounts its text mentions. What has no name keeps its id.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="connector">Asks the provider.</param>
        /// <param name="chatEvent">The message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task NameAsync(ChatConnection connection, IChatConnector connector, ChatEvent chatEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(connector);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (chatEvent.AccountId == null) return;
            if (chatEvent.AccountName != null)
            {
                // The service sent it with the message, so a linked account takes it over.
                chatEvent.AccountName = Clean(chatEvent.AccountName);
                ChatPerson? person = await _Database.ChatPeople.ReadByAccountAsync(connection.Id, chatEvent.AccountId, token).ConfigureAwait(false);
                if (person != null && chatEvent.AccountName != null && person.AccountName != chatEvent.AccountName) await KeepAsync(person, chatEvent.AccountName, token).ConfigureAwait(false);
                return;
            }

            if (!Asks(connection)) return;
            chatEvent.AccountName = await FindAsync(connection, connector, chatEvent.AccountId, token).ConfigureAwait(false);
            foreach (string account in _Account.Matches(chatEvent.Text).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal).Take(_MaxInText).ToList())
            {
                string? name = await FindAsync(connection, connector, account, token).ConfigureAwait(false);
                if (name != null) chatEvent.Text = Regex.Replace(chatEvent.Text, "@" + account + "\\b", _ => "@" + name, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
            }
        }

        /// <summary>
        /// Read the names of linked accounts that are old or missing.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="connector">Asks the provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many names changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<int> RefreshAsync(ChatConnection connection, IChatConnector connector, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(connector);
            if (!Asks(connection)) return 0;
            int changed = 0;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            foreach (ChatPerson person in await _Database.ChatPeople.EnumerateStaleNamesAsync(connection.Id, now - KnownFor, now - MissedFor, _Batch, token).ConfigureAwait(false))
            {
                string? name;
                try
                {
                    name = Clean(await connector.FindNameAsync(person.AccountId, token).ConfigureAwait(false));
                }
                catch (ChatConnectorException ex)
                {
                    _Logging.Debug(_Header + "names of " + connection.Id + " were not read: " + ex.Code);
                    if (ex.Code == ChatConnectorException.Limited) break;
                    name = null;
                }

                _Known[connection.Id + "/" + person.AccountId] = new ChatName { Name = name ?? person.AccountName, ReadUtc = now };
                if (await KeepAsync(person, name, token).ConfigureAwait(false)) changed++;
            }

            return changed;
        }

        // Teams needs no asking, and without the permission Slack would only refuse.
        private static bool Asks(ChatConnection connection)
        {
            return connection.Provider == ChatProviderEnum.Slack && connection.MissingPermissions.All(p => p.Permission != SlackPermissions.Users);
        }

        private async Task<bool> KeepAsync(ChatPerson person, string? name, CancellationToken token)
        {
            await _Database.ChatPeople.RecordNameAsync(person.Id, name, _Time.GetUtcNow().UtcDateTime, token).ConfigureAwait(false);
            if (name == null || name == person.AccountName) return false;
            person.AccountName = name;
            _People.OnChanged?.Invoke(person);
            return true;
        }

        private async Task<string?> FindAsync(ChatConnection connection, IChatConnector connector, string accountId, CancellationToken token)
        {
            string key = connection.Id + "/" + accountId;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            if (_Known.TryGetValue(key, out ChatName? known) && now - known.ReadUtc < (known.Name == null ? MissedFor : KnownFor)) return known.Name;
            string? name = null;
            try
            {
                name = Clean(await connector.FindNameAsync(accountId, token).ConfigureAwait(false));
            }
            catch (ChatConnectorException ex)
            {
                // A name is never worth losing the message for.
                _Logging.Debug(_Header + "a name of " + connection.Id + " was not read: " + ex.Code);
            }

            if (_Known.Count >= _MaxKept) _Known.Clear();
            _Known[key] = new ChatName { Name = name ?? known?.Name, ReadUtc = now };
            return name ?? known?.Name;
        }

        // People choose their name themselves: it stays one short line.
        private static string? Clean(string? name)
        {
            StringBuilder text = new StringBuilder();
            foreach (char c in name ?? String.Empty) text.Append(Char.IsControl(c) ? ' ' : c);
            string clean = text.ToString().Trim();
            if (clean.Length > _MaxNameLength) clean = clean.Substring(0, Char.IsHighSurrogate(clean[_MaxNameLength - 1]) ? _MaxNameLength - 1 : _MaxNameLength).TrimEnd();
            return clean.Length == 0 ? null : clean;
        }
    }
}
