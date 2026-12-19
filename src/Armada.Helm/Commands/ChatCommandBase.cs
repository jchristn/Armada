namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// What the commands of <c>armada chat</c> share: finding a connection or a link by name, and following what was set off.
    /// </summary>
    /// <typeparam name="TSettings">Settings.</typeparam>
    public abstract class ChatCommandBase<TSettings> : BaseCommand<TSettings> where TSettings : CommandSettings
    {
        /// <summary>
        /// How long a command waits for a connection or a post, in seconds.
        /// </summary>
        protected const int PatienceSeconds = 20;

        /// <summary>
        /// A connection by name or id.
        /// </summary>
        /// <param name="connection">Name or id.</param>
        /// <returns>The connection, or null.</returns>
        protected Task<ChatConnection?> ReadConnectionAsync(string connection)
        {
            return GetAsync<ChatConnection>("/api/v1/chat/connections/" + Uri.EscapeDataString(connection.Trim()));
        }

        /// <summary>
        /// The id of a connection given as a filter.
        /// </summary>
        /// <param name="connection">Name or id, or null.</param>
        /// <returns>The id, or null without a filter.</returns>
        protected async Task<string?> ConnectionIdAsync(string? connection)
        {
            return String.IsNullOrWhiteSpace(connection) ? null : (await ReadConnectionAsync(connection).ConfigureAwait(false))?.Id;
        }

        /// <summary>
        /// The id of an employee given as a filter.
        /// </summary>
        /// <param name="employee">Name or id, or null.</param>
        /// <returns>The id, or null without a filter.</returns>
        protected async Task<string?> EmployeeIdAsync(string? employee)
        {
            return String.IsNullOrWhiteSpace(employee) ? null : (await GetAsync<Employee>("/api/v1/employees/" + Uri.EscapeDataString(employee.Trim())).ConfigureAwait(false))?.Id;
        }

        /// <summary>
        /// A link by its id or the name of its channel.
        /// </summary>
        /// <param name="link">Id or channel name.</param>
        /// <returns>The link, or null.</returns>
        /// <exception cref="ArgumentException">Thrown when no link, or more than one, has the name.</exception>
        protected async Task<ChatLink?> ReadLinkAsync(string link)
        {
            string wanted = link.Trim();
            if (wanted.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal)) return await GetAsync<ChatLink>("/api/v1/chat/links/" + Uri.EscapeDataString(wanted)).ConfigureAwait(false);
            List<ChatLink> all = await EnumerateAllAsync<ChatLink>("/api/v1/chat/links/enumerate").ConfigureAwait(false) ?? new List<ChatLink>();
            List<ChatLink> found = all.Where(l => l.ChannelId == wanted || String.Equals(l.ChannelName?.TrimStart('#'), wanted.TrimStart('#'), StringComparison.OrdinalIgnoreCase)).ToList();
            if (found.Count == 1) return found[0];
            throw new ArgumentException((found.Count == 0 ? "No linked channel is named " : "More than one linked channel is named ") + wanted + ". See armada chat link list, and use the ID.");
        }

        /// <summary>
        /// The names of the connections by id.
        /// </summary>
        /// <returns>The names.</returns>
        protected async Task<Dictionary<string, string>> ConnectionNamesAsync()
        {
            List<ChatConnection>? all = await EnumerateAllAsync<ChatConnection>("/api/v1/chat/connections/enumerate").ConfigureAwait(false);
            return (all ?? new List<ChatConnection>()).ToDictionary(c => c.Id, c => c.Name, StringComparer.Ordinal);
        }

        /// <summary>
        /// The names of the linked channels by link id.
        /// </summary>
        /// <returns>The names.</returns>
        protected async Task<Dictionary<string, string>> ChannelNamesAsync()
        {
            List<ChatLink>? all = await EnumerateAllAsync<ChatLink>("/api/v1/chat/links/enumerate").ConfigureAwait(false);
            return (all ?? new List<ChatLink>()).ToDictionary(l => l.Id, l => ChatWords.Channel(OrganizationWords.English, l.ChannelId, l.ChannelName), StringComparer.Ordinal);
        }

        /// <summary>
        /// What the options of a link ask for. What was left out stays null and is kept.
        /// </summary>
        /// <param name="settings">Options.</param>
        /// <returns>The request.</returns>
        protected async Task<ChatLinkRequest> RequestAsync(ChatLinkFieldSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ChatLinkRequest request = new ChatLinkRequest
            {
                Employee = settings.Employee,
                LineageId = settings.Lineage,
                Listen = BlackBoxCli.ParseEnum<ChatListenEnum>("--listen", settings.Listen),
                Show = BlackBoxCli.ParseEnum<ChatShowEnum>("--show", settings.Show),
                HasOutsidePeople = settings.OutsidePeople,
                OutsidersMayWake = settings.OutsidersMayWake,
                AnswerKinds = AnswerKinds(settings.AnswerKinds)
            };
            if (settings.People == null || settings.People.Length == 0) return request;
            if (settings.People.Any(p => String.Equals(p.Trim(), "everybody", StringComparison.OrdinalIgnoreCase)))
            {
                request.Posters = ChatPostersEnum.LinkedPeople;
                return request;
            }

            request.Posters = ChatPostersEnum.NamedPeople;
            request.UserIds = new List<string>();
            foreach (string person in settings.People) request.UserIds.Add(await ReadUserIdAsync(person).ConfigureAwait(false));
            return request;
        }

        // The kinds given with --answer-kind, null when the option was left out, and empty for 'none'. The server says which kinds it takes.
        internal static List<string>? AnswerKinds(string[]? given)
        {
            if (given == null || given.Length == 0) return null;
            List<string> kinds = given.SelectMany(k => k.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
            return kinds.Any(k => String.Equals(k, "none", StringComparison.OrdinalIgnoreCase)) ? new List<string>() : kinds.Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Wait until a connection stands or fails, then say how it is and what comes next.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Exit code: 1 when a person must act.</returns>
        protected async Task<int> FollowAsync(ChatConnection connection, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(connection);
            for (int waited = 0; waited < PatienceSeconds && connection.State == ChatConnectionStateEnum.Connecting; waited++)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), token).ConfigureAwait(false);
                connection = await ReadConnectionAsync(connection.Id).ConfigureAwait(false) ?? connection;
            }

            ChatRendering.WriteConnection(connection);
            if (connection.State == ChatConnectionStateEnum.Failed) return 1;
            AnsiConsole.MarkupLine("Next: link your own account with [green]armada chat person link " + connection.Id + "[/], and a channel with [green]armada chat link add " + connection.Id + " <channel> --kind Office --employee <executive>[/].");
            return 0;
        }
    }
}
