namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat.Slack;

    /// <summary>
    /// Channel links (AG-16.3): what a channel is tied to, who may post through it, which messages count and how much it
    /// shows. A channel without a link is neither read nor posted in. Thread safe.
    /// </summary>
    public sealed class ChatLinkService
    {
        #region Public-Members

        /// <summary>
        /// Most links of one tenant.
        /// </summary>
        public const int MaxLinks = 500;

        /// <summary>
        /// Asks the provider about a channel through the open connection, or null when nothing holds connections here. It
        /// answers null when the provider does not say.
        /// </summary>
        public Func<ChatConnection, string, CancellationToken, Task<ChatChannel?>>? FindChannel { get; set; } = null;

        /// <summary>
        /// Called after a link was added, changed or deleted.
        /// </summary>
        public Action<ChatLink>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const int _MaxChannelIdLength = 512;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public ChatLinkService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Link a channel.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="request">The channel, what it is tied to, and its settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is missing or wrong, or the channel has a link.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        public async Task<ChatLink> CreateAsync(AuthContext caller, ChatLinkRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = ChatAdmin.RequireAdmin(caller, ChatAdmin.LinkAct);
            CollectionBounds.Validate(request);
            if (request.Kind == null) throw new ArgumentException("Kind is required: Office, TeamFeed, Lineage or NeedsYou.", nameof(request));
            if (String.IsNullOrWhiteSpace(request.ConnectionId)) throw new ArgumentException("ConnectionId is required.", nameof(request));
            ChatConnection connection = await ConnectionAsync(tenantId, request.ConnectionId, token).ConfigureAwait(false) ?? throw new ArgumentException("No chat connection " + request.ConnectionId + " in the tenant.", nameof(request));
            string channelId = await ReadChannelIdAsync(connection, request.ChannelId, token).ConfigureAwait(false);
            bool direct = channelId == ChatLink.Direct;
            if (direct && request.Kind != ChatLinkKindEnum.Office && request.Kind != ChatLinkKindEnum.NeedsYou) throw new ArgumentException("Direct messages can be tied to an Office or to NeedsYou. A team or a piece of work needs a channel.", nameof(request));
            List<ChatLink> existing = await _Database.ChatLinks.EnumerateByChannelAsync(connection.Id, channelId, token).ConfigureAwait(false);
            if (existing.Any(l => !direct || l.Kind == request.Kind)) throw new ArgumentException("This channel is linked already (" + existing[0].Id + "). Change or delete that link first.", nameof(request));
            if (await _Database.ChatLinks.CountAsync(tenantId, token).ConfigureAwait(false) >= MaxLinks) throw new ArgumentException("The tenant has " + MaxLinks + " channel links, the most it may have. Delete one first.", nameof(request));

            ChatLink link = new ChatLink { TenantId = tenantId, ConnectionId = connection.Id, ChannelId = channelId, Kind = request.Kind.Value, CreatedByUserId = caller.UserId };
            await ApplyAsync(link, request, token).ConfigureAwait(false);
            if (!direct && FindChannel != null)
            {
                ChatChannel? found = null;
                try
                {
                    found = await FindChannel(connection, channelId, token).ConfigureAwait(false);
                }
                catch (ChatConnectorException)
                {
                    // The link works without the channel's name. CheckAsync says why there is none.
                }

                link.ChannelName = found?.Name;
                // The provider can say that outsiders read it. Only an admin can say that they do not matter, and nobody does here.
                if (found?.HasOutsidePeople == true) link.HasOutsidePeople = true;
                RequireInside(link);
            }

            await _Database.ChatLinks.CreateAsync(link, token).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, tenantId, "add_chat_link", link.Id, "Linked the channel " + (link.ChannelName ?? link.ChannelId) + " of " + connection.Name + " as " + link.Kind + ".", token).ConfigureAwait(false);
            OnChanged?.Invoke(link);
            return link;
        }

        /// <summary>
        /// Ask the service about a channel before it is linked: whether it exists, whether the app is in it, and its name.
        /// </summary>
        /// <param name="caller">An admin of the tenant.</param>
        /// <param name="connectionId">Connection, by id or name.</param>
        /// <param name="request">The channel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the service says.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no channel is named.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such connection.</exception>
        public async Task<ChatChannelCheck> CheckAsync(AuthContext caller, string? connectionId, ChatChannelCheckRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ChatConnection connection = await ConnectionAsync(ChatAdmin.TenantOf(caller), connectionId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Chat connection not found: " + connectionId + ".");
            ChatChannelCheck check = new ChatChannelCheck { ChannelId = await ReadChannelIdAsync(connection, request.ChannelId, token).ConfigureAwait(false) };
            if (check.ChannelId == ChatLink.Direct)
            {
                check.Ready = true;
                check.Message = "Everybody can write to the app directly, after linking their account.";
                return check;
            }

            check.LinkId = (await _Database.ChatLinks.EnumerateByChannelAsync(connection.Id, check.ChannelId, token).ConfigureAwait(false)).FirstOrDefault()?.Id;
            await AskAsync(connection, check, token).ConfigureAwait(false);
            if (check.LinkId == null) return check;
            check.Ready = false;
            check.Code = "linked";
            check.Message = "This channel is linked already. Change that link, or delete it first.";
            return check;
        }

        /// <summary>
        /// Ask the service about the channel of a link that exists: whether it is still there and the app is in it.
        /// </summary>
        /// <param name="connection">Its connection.</param>
        /// <param name="link">The link.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the service says, with the link's id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<ChatChannelCheck> InspectAsync(ChatConnection connection, ChatLink link, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(link);
            ChatChannelCheck check = new ChatChannelCheck { ChannelId = link.ChannelId, LinkId = link.Id };
            if (link.ChannelId == ChatLink.Direct) check.Ready = true;
            else await AskAsync(connection, check, token).ConfigureAwait(false);
            return check;
        }

        /// <summary>
        /// Change a link. A field left out is kept.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="id">Link (chl_ prefix).</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is wrong.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such link.</exception>
        public async Task<ChatLink> UpdateAsync(AuthContext caller, string? id, ChatLinkRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ChatAdmin.RequireAdmin(caller, ChatAdmin.LinkAct);
            CollectionBounds.Validate(request);
            ChatLink link = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if ((request.Kind != null && request.Kind != link.Kind) || (request.ConnectionId != null && request.ConnectionId.Trim() != link.ConnectionId) || (request.ChannelId != null && request.ChannelId.Trim() != link.ChannelId))
                throw new ArgumentException("The connection, the channel and the kind of a link do not change. Add another link.", nameof(request));
            await ApplyAsync(link, request, token).ConfigureAwait(false);
            await _Database.ChatLinks.UpdateAsync(link, token).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, link.TenantId, "update_chat_link", link.Id, "Changed the link of the channel " + (link.ChannelName ?? link.ChannelId) + ".", token).ConfigureAwait(false);
            OnChanged?.Invoke(link);
            return link;
        }

        /// <summary>
        /// Delete a link. The channel is neither read nor posted in from then on, and its conversations stay.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="id">Link (chl_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such link.</exception>
        public async Task DeleteAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ChatAdmin.RequireAdmin(caller, ChatAdmin.LinkAct);
            ChatLink link = await ReadAsync(caller, id, token).ConfigureAwait(false);
            await _Database.ChatLinks.DeleteAsync(link.TenantId, link.Id, token).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, link.TenantId, "delete_chat_link", link.Id, "Deleted the link of the channel " + (link.ChannelName ?? link.ChannelId) + ".", token).ConfigureAwait(false);
            OnChanged?.Invoke(link);
        }

        /// <summary>
        /// Read a link of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Link (chl_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such link.</exception>
        public async Task<ChatLink> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ChatLink? link = String.IsNullOrWhiteSpace(id) ? null : await _Database.ChatLinks.ReadAsync(ChatAdmin.TenantOf(caller), id.Trim(), token).ConfigureAwait(false);
            return link ?? throw new KeyNotFoundException("Chat link not found: " + id + ".");
        }

        /// <summary>
        /// One page of the links of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<EnumerationResult<ChatLink>> EnumerateAsync(AuthContext caller, ChatLinkEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            return _Database.ChatLinks.EnumerateAsync(request, ChatAdmin.TenantOf(caller), request.ConnectionId, request.EmployeeId, token);
        }

        /// <summary>
        /// Whether a linked person may post through a link.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="userId">Armada user.</param>
        /// <returns>True when they may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the link is null.</exception>
        public static bool MayPost(ChatLink link, string userId)
        {
            ArgumentNullException.ThrowIfNull(link);
            return link.Posters == ChatPostersEnum.LinkedPeople || link.UserIds.Contains(userId, StringComparer.Ordinal);
        }

        #endregion

        #region Private-Methods

        private async Task AskAsync(ChatConnection connection, ChatChannelCheck check, CancellationToken token)
        {
            try
            {
                ChatChannel? found = FindChannel == null ? throw new ChatConnectorException("unavailable", "The channel cannot be checked here.", false) : await FindChannel(connection, check.ChannelId, token).ConfigureAwait(false);
                Describe(check, connection.Provider, found);
            }
            catch (ChatConnectorException ex)
            {
                // Without the permission to ask, a channel can still be linked: the test post says whether it works.
                check.Ready = ex.Code == SlackErrors.MissingScope;
                check.Code = ex.Code;
                check.Message = ex.Code == SlackErrors.MissingScope ? "The app may not look channels up, so this was not checked. Link the channel and send a test message." : ex.Message;
            }
        }

        private static void Describe(ChatChannelCheck check, ChatProviderEnum provider, ChatChannel? found)
        {
            bool slack = provider == ChatProviderEnum.Slack;
            check.Exists = found == null ? false : slack || found.AppIsIn == true ? true : null;
            check.AppIsIn = found?.AppIsIn;
            check.Name = found?.Name;
            check.HasOutsidePeople = found != null && slack ? found.HasOutsidePeople : null;
            if (found == null) Blocked(check, "not_found", "Slack knows no such channel, or it is private and the app is not in it. Check the link, and invite the app into a private channel first.");
            else if (found.IsArchived) Blocked(check, "archived", "This channel is archived. It takes no messages.");
            else if (found.AppIsIn == false) Blocked(check, "not_in_channel", slack ? "The app is not in this channel. Write /invite and the app's name there, then check again."
                : "The app is not in this channel, or there is no such channel. Install the app in the team, then check again. It cannot work in a private channel.");
            else
            {
                check.Ready = true;
                check.Message = found.HasOutsidePeople ? "The app is in this channel. People from outside the organization read it." : "The app is in this channel.";
            }
        }

        private static void Blocked(ChatChannelCheck check, string code, string message)
        {
            check.Code = code;
            check.Message = message;
        }

        private async Task<string> ReadChannelIdAsync(ChatConnection connection, string? given, CancellationToken token)
        {
            string channelId = ChatChannelReference.Read(connection.Provider, given);
            if (channelId.Length == 0 || channelId.Length > _MaxChannelIdLength) throw new ArgumentException("ChannelId is required: the channel's id at the provider, the link to it, the #name of a Slack channel, or \"direct\" for direct messages to the app.", nameof(given));
            if (!channelId.StartsWith('#')) return channelId;
            string paste = " In Slack, right-click the channel, choose Copy, Copy link, and give that link.";
            ChatChannel? found;
            try
            {
                found = FindChannel == null ? null : await FindChannel(connection, channelId, token).ConfigureAwait(false);
            }
            catch (ChatConnectorException ex)
            {
                throw new ArgumentException((ex.Code == SlackErrors.MissingScope ? "The app may not look channels up by name." : channelId + " could not be looked up: " + ex.Message) + paste, nameof(given), ex);
            }

            return found?.Id ?? throw new ArgumentException("The app sees no channel " + channelId + ". Check the name. A private channel shows up after you invite the app to it." + paste, nameof(given));
        }

        private async Task<ChatConnection?> ConnectionAsync(string tenantId, string? idOrName, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            ChatConnection? connection = await _Database.ChatConnections.ReadAsync(key, token).ConfigureAwait(false);
            return connection != null && connection.TenantId == tenantId ? connection : await _Database.ChatConnections.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
        }

        private async Task ApplyAsync(ChatLink link, ChatLinkRequest request, CancellationToken token)
        {
            if (request.Employee != null)
            {
                if (link.Kind != ChatLinkKindEnum.Office && link.Kind != ChatLinkKindEnum.TeamFeed) throw new ArgumentException("Employee is for Office and TeamFeed.", nameof(request));
                string key = request.Employee.Trim();
                Employee? employee = key.Length == 0 ? null : await EmployeeScopeLookup.ReadAsync(_Database, link.TenantId, key, null, token).ConfigureAwait(false);
                if (employee == null || employee.TenantId != link.TenantId) throw new ArgumentException("No employee " + key + " in the tenant.", nameof(request));
                if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired. Name another employee.", nameof(request));
                if (link.Kind == ChatLinkKindEnum.Office && (!employee.HasOffice || employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote))
                    throw new ArgumentException(employee.Name + " has no office: people talk to executives. Name an executive.", nameof(request));
                link.EmployeeId = employee.Id;
            }

            if ((link.Kind == ChatLinkKindEnum.Office || link.Kind == ChatLinkKindEnum.TeamFeed) && link.EmployeeId == null) throw new ArgumentException("Employee is required: the executive of an Office, or the manager of a TeamFeed.", nameof(request));
            if (request.LineageId != null)
            {
                if (link.Kind != ChatLinkKindEnum.Lineage) throw new ArgumentException("LineageId is for the kind Lineage.", nameof(request));
                Lineage? lineage = String.IsNullOrWhiteSpace(request.LineageId) ? null : await _Database.Lineages.ReadAsync(request.LineageId.Trim(), token).ConfigureAwait(false);
                if (lineage == null || lineage.TenantId != link.TenantId) throw new ArgumentException("No lineage " + request.LineageId + " in the tenant.", nameof(request));
                link.LineageId = lineage.Id;
            }

            if (link.Kind == ChatLinkKindEnum.Lineage && link.LineageId == null) throw new ArgumentException("LineageId is required for the kind Lineage.", nameof(request));
            if (request.Posters != null) link.Posters = request.Posters.Value;
            if (request.UserIds != null)
            {
                List<string> users = new List<string>();
                foreach (string userId in request.UserIds.Where(u => !String.IsNullOrWhiteSpace(u)).Select(u => u.Trim()).Distinct(StringComparer.Ordinal))
                {
                    if (await _Database.Users.ReadAsync(link.TenantId, userId, token).ConfigureAwait(false) == null) throw new ArgumentException("No user " + userId + " in the tenant.", nameof(request));
                    users.Add(userId);
                }

                link.UserIds = users;
            }

            if (link.Posters == ChatPostersEnum.LinkedPeople) link.UserIds = new List<string>();
            else if (link.UserIds.Count == 0) throw new ArgumentException("NamedPeople needs UserIds: the people who may post.", nameof(request));
            if (request.Listen != null) link.Listen = request.Listen.Value;
            if (request.Show != null) link.Show = request.Show.Value;
            if (request.HasOutsidePeople != null) link.HasOutsidePeople = request.HasOutsidePeople.Value;
            if (request.OutsidersMayWake != null) link.OutsidersMayWake = request.OutsidersMayWake.Value;
            if (link.OutsidersMayWake && (link.Kind != ChatLinkKindEnum.Office || link.ChannelId == ChatLink.Direct)) throw new ArgumentException("OutsidersMayWake is for the channel of an Office.", nameof(request));
            if (request.Enabled != null) link.Enabled = request.Enabled.Value;
            if (request.AnswerKinds != null) link.AnswerKinds = AnswerKinds(link, request.AnswerKinds);
            RequireInside(link);
        }

        // Nobody answers from chat unless an admin names the kind, and what stays with a signed-in person cannot be named.
        private static List<string> AnswerKinds(ChatLink link, List<string> wanted)
        {
            List<string> names = wanted.Where(k => !String.IsNullOrWhiteSpace(k)).Select(k => k.Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (names.Count > 0 && link.Kind != ChatLinkKindEnum.NeedsYou) throw new ArgumentException("AnswerKinds is for the kind NeedsYou.");
            List<string> possible = InboxKindCatalog.All.Where(k => InboxKindCatalog.ForChat(k).Count > 0).Select(k => k.Name).ToList();
            string? other = names.FirstOrDefault(n => !possible.Contains(n));
            if (other != null) throw new ArgumentException(other + " cannot be answered from chat. AnswerKinds takes " + String.Join(", ", possible) + ".");
            return names;
        }

        private static void RequireInside(ChatLink link)
        {
            if (link.HasOutsidePeople && (link.Kind == ChatLinkKindEnum.TeamFeed || link.Kind == ChatLinkKindEnum.Lineage || link.Kind == ChatLinkKindEnum.NeedsYou))
                throw new ArgumentException("People from outside the organization read this channel. What employees say to each other and what waits for a decision is not for them. Use a channel of your own people.");
        }

        #endregion
    }
}
