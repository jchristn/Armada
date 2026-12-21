namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Who a chat account is (AG-16.4). A person makes a one-time code in a signed-in session and sends it to the app in a
    /// direct message; from then on the account counts as them. Nothing of their rights is stored: the Armada account is read
    /// on every message, so removing it, or its place in an office, works at once. Thread safe.
    /// </summary>
    public sealed class ChatPeopleService
    {
        #region Public-Members

        /// <summary>
        /// How long a code works.
        /// </summary>
        public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Wrong codes one account may send within <see cref="CodeLifetime"/>.
        /// </summary>
        public const int MaxWrongCodes = 5;

        /// <summary>
        /// The word before the code in the direct message.
        /// </summary>
        public const string LinkWord = "link";

        /// <summary>
        /// Called after an account was linked or unlinked.
        /// </summary>
        public Action<ChatPerson>? OnChanged { get; set; } = null;

        #endregion

        #region Internal-Members

        /// <summary>
        /// Accounts whose wrong codes are kept in memory. When full, the pauses that ended go first, then the accounts that
        /// are not paused, oldest first, so that wrong codes from many other accounts cannot end a pause (O-29).
        /// </summary>
        internal int MaxTracked { get; set; } = 10000;

        #endregion

        #region Private-Members

        // Without the letters and digits that look alike.
        private const string _Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        private const int _CodeLength = 10;
        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;
        private readonly ConcurrentDictionary<string, List<DateTime>> _Wrong = new ConcurrentDictionary<string, List<DateTime>>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public ChatPeopleService(DatabaseDriver database, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Make a one-time code for the caller's own account. An earlier code of theirs stops working.
        /// </summary>
        /// <param name="caller">A signed-in person.</param>
        /// <param name="connectionId">Connection (chc_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, shown this once.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is no signed-in person, or their account is held back.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such connection.</exception>
        public async Task<ChatLinkCodeResult> CreateCodeAsync(AuthContext caller, string? connectionId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PersonProof.Require(caller, ChatAdmin.AccountAct);
            string tenantId = ChatAdmin.TenantOf(caller);
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            ActRefusal? held = await AccountChangeService.ReadHoldAsync(_Database, caller, now, token).ConfigureAwait(false);
            if (held != null) throw new PersonOnlyException(held.Message, held.Code);
            ChatConnection? connection = String.IsNullOrWhiteSpace(connectionId) ? null : await _Database.ChatConnections.ReadAsync(connectionId.Trim(), token).ConfigureAwait(false);
            if (connection == null || connection.TenantId != tenantId) throw new KeyNotFoundException("Chat connection not found: " + connectionId + ".");
            string code = RandomNumberGenerator.GetString(_Alphabet, _CodeLength);
            ChatLinkCode stored = new ChatLinkCode { TenantId = tenantId, ConnectionId = connection.Id, UserId = caller.UserId!, CodeHash = Hash(code), CreatedUtc = now, ExpiresUtc = now + CodeLifetime };
            await _Database.ChatPeople.CreateCodeAsync(stored, now, token).ConfigureAwait(false);
            return new ChatLinkCodeResult
            {
                Code = code,
                ExpiresUtc = stored.ExpiresUtc,
                Instruction = "Send this to the Armada app in " + connection.Provider + " as a direct message: " + LinkWord + " " + code
            };
        }

        /// <summary>
        /// The code in a direct message, or null when it has none: "link CODE", or the code alone.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The code, or null.</returns>
        public static string? ReadCode(string? text)
        {
            string trimmed = (text ?? String.Empty).Trim();
            bool worded = trimmed.StartsWith(LinkWord + " ", StringComparison.OrdinalIgnoreCase);
            if (worded) trimmed = trimmed.Substring(LinkWord.Length + 1).Trim();
            if (trimmed.Length != _CodeLength) return null;
            string code = trimmed.ToUpperInvariant();
            // Alone, only what is written as a code counts, so that an ordinary word of ten letters is not taken for one.
            if (!worded && !String.Equals(code, trimmed, StringComparison.Ordinal)) return null;
            foreach (char c in code) if (!_Alphabet.Contains(c, StringComparison.Ordinal)) return null;
            return code;
        }

        /// <summary>
        /// Link an account with a code that arrived in a direct message. The answer is for that account.
        /// </summary>
        /// <param name="connection">Connection it arrived on.</param>
        /// <param name="accountId">Account, by the provider's id.</param>
        /// <param name="accountName">Its name, or null.</param>
        /// <param name="code">Code.</param>
        /// <param name="directChannelId">The direct conversation it arrived in, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<string> ClaimAsync(ChatConnection connection, string accountId, string? accountName, string code, string? directChannelId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            if (String.IsNullOrEmpty(accountId)) throw new ArgumentNullException(nameof(accountId));
            if (String.IsNullOrEmpty(code)) throw new ArgumentNullException(nameof(code));
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            string key = connection.Id + "/" + accountId;
            if (TooManyWrong(key, now)) return "Too many wrong codes. Wait ten minutes, then make a new one in Armada.";
            ChatPerson? before = await _Database.ChatPeople.ReadByAccountAsync(connection.Id, accountId, token).ConfigureAwait(false);
            if (before != null && await ReadActiveAsync(before.TenantId, before.UserId, token).ConfigureAwait(false) != null)
                return "This chat account is linked already. Unlink it in Armada first to link it to somebody else.";
            ChatLinkCode? taken = await _Database.ChatPeople.TakeCodeAsync(connection.Id, Hash(code), now, token).ConfigureAwait(false);
            UserMaster? user = taken == null ? null : await ReadActiveAsync(taken.TenantId, taken.UserId, token).ConfigureAwait(false);
            if (taken == null || user == null || taken.TenantId != connection.TenantId)
            {
                RecordWrong(key, now);
                return "This code does not work. A code works once and for ten minutes. Make a new one in Armada, in Settings > Integrations > Chat.";
            }

            // A link to a user who is gone gives way to the new one.
            if (before != null) await _Database.ChatPeople.DeleteAsync(before.TenantId, before.Id, token).ConfigureAwait(false);
            ChatPerson person = new ChatPerson { TenantId = connection.TenantId, ConnectionId = connection.Id, AccountId = accountId, AccountName = accountName, UserId = user.Id, DirectChannelId = directChannelId, CreatedUtc = now, LastSeenUtc = now };
            await _Database.ChatPeople.CreateAsync(person, token).ConfigureAwait(false);
            _Wrong.TryRemove(key, out List<DateTime>? _);
            AuthContext caller = AuthContext.Authenticated(user.TenantId, user.Id, false, false, "ChatLinkCode");
            await ChatAdmin.AuditAsync(_Database, caller, connection.TenantId, "link_chat_account", person.Id, "Linked the " + connection.Provider + " account " + (accountName ?? accountId) + ".", token).ConfigureAwait(false);
            OnChanged?.Invoke(person);
            return "Linked. From now on what you write here counts as " + NameOf(user) + " in Armada. You can unlink it in Armada at any time.";
        }

        /// <summary>
        /// Who an account is now, or null for somebody from outside: the account is not linked, or its Armada user or tenant
        /// was turned off or removed.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="accountId">Account, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The person, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public async Task<ChatSpeaker?> FindAsync(ChatConnection connection, string? accountId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            if (String.IsNullOrEmpty(accountId)) return null;
            ChatPerson? person = await _Database.ChatPeople.ReadByAccountAsync(connection.Id, accountId, token).ConfigureAwait(false);
            if (person == null || person.TenantId != connection.TenantId) return null;
            UserMaster? user = await ReadActiveAsync(person.TenantId, person.UserId, token).ConfigureAwait(false);
            if (user == null) return null;
            // No credential kind: CallerKinds never takes it for a signed-in person, so nothing PersonOnlyActs keeps passes with it.
            return new ChatSpeaker { Person = person, Name = NameOf(user), Caller = AuthContext.Authenticated(user.TenantId, user.Id, user.IsAdmin, user.IsTenantAdmin, "Chat", null, NameOf(user)) };
        }

        /// <summary>
        /// One page of linked accounts: the caller's own, and every one of the tenant for its admin.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<EnumerationResult<ChatPerson>> EnumerateAsync(AuthContext caller, ChatPersonEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            return _Database.ChatPeople.EnumerateAsync(request, ChatAdmin.TenantOf(caller), request.ConnectionId, ShownTo(caller, request.UserId), token);
        }

        /// <summary>
        /// Whose linked accounts a caller may list: an admin anybody's, everybody else their own.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="userId">The person asked for, or null for all.</param>
        /// <returns>The person to list, or null for all.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public static string? ShownTo(AuthContext caller, string? userId)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return caller.IsAdmin || caller.IsTenantAdmin ? userId : caller.UserId ?? "-";
        }

        /// <summary>
        /// Unlink an account: one's own, or anybody's for an admin of the tenant. It works at once.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Linked account (chp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is the run of an employee.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when there is no such account that the caller may see.</exception>
        public async Task UnlinkAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (CallerKinds.IsRun(caller)) throw new UnauthorizedAccessException("Unlinking a chat account is a person's act.");
            string tenantId = ChatAdmin.TenantOf(caller);
            ChatPerson? person = String.IsNullOrWhiteSpace(id) ? null : await _Database.ChatPeople.ReadAsync(tenantId, id.Trim(), token).ConfigureAwait(false);
            if (person == null || (!caller.IsAdmin && !caller.IsTenantAdmin && person.UserId != caller.UserId)) throw new KeyNotFoundException("Linked chat account not found: " + id + ".");
            await _Database.ChatPeople.DeleteAsync(tenantId, person.Id, token).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, tenantId, "unlink_chat_account", person.Id, "Unlinked the chat account " + (person.AccountName ?? person.AccountId) + " of user " + person.UserId + ".", token).ConfigureAwait(false);
            OnChanged?.Invoke(person);
        }

        #endregion

        #region Private-Methods

        private async Task<UserMaster?> ReadActiveAsync(string tenantId, string userId, CancellationToken token)
        {
            UserMaster? user = await _Database.Users.ReadAsync(tenantId, userId, token).ConfigureAwait(false);
            if (user == null || !user.Active) return null;
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false);
            return tenant != null && tenant.AllowsAccess ? user : null;
        }

        private bool TooManyWrong(string key, DateTime now)
        {
            if (!_Wrong.TryGetValue(key, out List<DateTime>? times)) return false;
            lock (times)
            {
                times.RemoveAll(t => now - t > CodeLifetime);
                return times.Count >= MaxWrongCodes;
            }
        }

        private void RecordWrong(string key, DateTime now)
        {
            if (_Wrong.Count >= MaxTracked && !_Wrong.ContainsKey(key)) Evict(now);
            List<DateTime> times = _Wrong.GetOrAdd(key, _ => new List<DateTime>());
            lock (times) times.Add(now);
        }

        // Makes room for a tenth of the entries: first those whose wrong codes all ended, then those not paused, then paused
        // ones, each oldest first. A pause is lost only when every tracked account is paused.
        private void Evict(DateTime now)
        {
            List<WrongCodeEntry> entries = new List<WrongCodeEntry>();
            foreach (KeyValuePair<string, List<DateTime>> pair in _Wrong)
            {
                lock (pair.Value)
                {
                    pair.Value.RemoveAll(t => now - t > CodeLifetime);
                    entries.Add(new WrongCodeEntry(pair.Key, pair.Value.Count, pair.Value.Count == 0 ? DateTime.MinValue : pair.Value[pair.Value.Count - 1]));
                }
            }

            int remove = entries.Count - (MaxTracked - Math.Max(1, MaxTracked / 10));
            foreach (WrongCodeEntry entry in entries.OrderBy(e => e.Count == 0 ? 0 : e.Count < MaxWrongCodes ? 1 : 2).ThenBy(e => e.Last))
            {
                if (remove <= 0 && entry.Count > 0) break;
                _Wrong.TryRemove(entry.Key, out List<DateTime>? _);
                remove--;
            }
        }

        private static string NameOf(UserMaster user)
        {
            string name = ((user.FirstName ?? String.Empty) + " " + (user.LastName ?? String.Empty)).Trim();
            return name.Length > 0 ? name : user.Email;
        }

        private static string Hash(string code)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
        }

        #endregion
    }
}
