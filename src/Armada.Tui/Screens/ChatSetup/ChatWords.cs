namespace Armada.Tui.Screens.ChatSetup
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// How chat connections, channel links, linked people and posts read. The CLI and the TUI say the words of the dashboard.
    /// </summary>
    public static class ChatWords
    {
        #region Private-Members

        private static readonly TimeSpan _SecretNotice = TimeSpan.FromDays(14);
        private static readonly TimeSpan _Patience = TimeSpan.FromMinutes(1);

        // What ends only when a person does something. Armada tries again by itself after any other failure.
        private static readonly HashSet<string> _NeedsPerson = new HashSet<string>(StringComparer.Ordinal)
        {
            "invalid_auth", "not_authed", "token_revoked", "token_expired", "account_inactive", "not_allowed_token_type", "no_credentials", "http_400", "http_401", "invalid_client", "unauthorized_client", "invalid_request", "invalid_tenant",
            "missing_scope", "no_permission", "link_disabled", "access_denied", "http_403", "socket_mode_disabled", "protocol_version",
            "app_in_use", "address_refused", "unsupported"
        };

        #endregion

        #region Public-Members

        /// <summary>
        /// The kinds of Needs You that a NeedsYou link can let people answer in chat, in the order of the form, each with its name
        /// and the buttons its cards get there (English catalog texts). The server decides with InboxKindCatalog.ForChat: chat can
        /// turn things down or try again, and every approval stays in Armada.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, string[]>> AnswerKinds { get; } = new List<KeyValuePair<string, string[]>>
        {
            new KeyValuePair<string, string[]>(InboxItemKinds.Review, new[] { "Reviews of finished work", "Deny" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.DeploymentApproval, new[] { "Deployments to approve", "Deny" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.Proposal, new[] { "Requests from employees", "Deny" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.CliPermission, new[] { "Commands a captain asks about", "Deny" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.LandingFailed, new[] { "Work that could not land", "Retry landing, Cancel the work" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.Failed, new[] { "Missions that failed", "Restart" }),
            new KeyValuePair<string, string[]>(InboxItemKinds.WakeAttention, new[] { "What a standing order found", "Resume, Pause" })
        };

        /// <summary>
        /// The words under the choice of what can be answered in chat.
        /// </summary>
        public const string AnswerKindsHint = "Nobody can answer from chat unless you choose a kind here. Chat can turn something down or try it again; every approval stays in Armada.";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of a kind of Needs You that can be answered in chat.
        /// </summary>
        /// <param name="kind">Kind name.</param>
        /// <returns>English catalog text, or the name itself for a kind chat cannot answer.</returns>
        public static string AnswerKind(string kind)
        {
            foreach (KeyValuePair<string, string[]> entry in AnswerKinds) if (entry.Key == kind) return entry.Value[0];
            return kind;
        }

        /// <summary>
        /// How many kinds a NeedsYou link lets people answer in chat, for a column headed "Answered in chat".
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="link">Link.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string AnswersShort(ITextLocalizer loc, ChatLink link)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(link);
            if (link.AnswerKinds.Count == 0) return loc.T("None");
            return loc.T("{kinds, plural, one {# kind} other {# kinds}}", LocalizationArgs.Of("kinds", link.AnswerKinds.Count));
        }

        /// <summary>
        /// What a NeedsYou link lets people answer in chat, in a few words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="link">Link.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Answers(ITextLocalizer loc, ChatLink link)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(link);
            if (link.AnswerKinds.Count == 0) return loc.T("Answered only in Armada");
            return loc.T("{kinds, plural, one {# kind can be answered in chat} other {# kinds can be answered in chat}}", LocalizationArgs.Of("kinds", link.AnswerKinds.Count));
        }

        /// <summary>
        /// The name of a chat service.
        /// </summary>
        /// <param name="provider">Service.</param>
        /// <returns>Its name, which is not translated.</returns>
        public static string Provider(ChatProviderEnum provider)
        {
            return provider == ChatProviderEnum.Teams ? "Microsoft Teams" : provider.ToString();
        }

        /// <summary>
        /// How a connection stands, in a few words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="connection">Connection.</param>
        /// <param name="severity">How bad it is: an error only when a person must act.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string State(ITextLocalizer loc, ChatConnection connection, out StatusSeverityEnum severity)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(connection);
            switch (connection.State)
            {
                case ChatConnectionStateEnum.Off:
                    severity = StatusSeverityEnum.Info;
                    return loc.T("Off");
                case ChatConnectionStateEnum.Connecting:
                    severity = StatusSeverityEnum.Warning;
                    return loc.T("Connecting");
                case ChatConnectionStateEnum.Connected:
                    severity = NeverCalled(connection) ? StatusSeverityEnum.Warning : StatusSeverityEnum.Success;
                    if (NeverCalled(connection)) return loc.T("Waiting for Microsoft");
                    return String.IsNullOrEmpty(connection.WorkspaceName) ? loc.T("Connected") : loc.T("Connected to {{name}}", LocalizationArgs.Of("name", connection.WorkspaceName));
                default:
                    bool again = !NeedsPerson(connection);
                    severity = again ? StatusSeverityEnum.Warning : StatusSeverityEnum.Error;
                    return loc.T(again ? "Trying again" : "Needs you to act");
            }
        }

        /// <summary>
        /// Why a connection stands that way and what helps, or null when there is nothing to say.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="connection">Connection.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <returns>Localized sentences, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? Reason(ITextLocalizer loc, ChatConnection connection, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(connection);
            switch (connection.State)
            {
                case ChatConnectionStateEnum.Off: return loc.T("Turned off. Nothing is read or posted.");
                case ChatConnectionStateEnum.Connecting: return nowUtc - connection.LastUpdateUtc > _Patience ? loc.T("This takes longer than usual. Armada keeps trying.") : null;
                case ChatConnectionStateEnum.Connected: return NeverCalled(connection) ? loc.T("Microsoft has not called yet. Check the messaging endpoint and the public address.") : null;
                default:
                    string reason = String.IsNullOrEmpty(connection.LastError) ? "" : loc.T(connection.LastError);
                    if (NeedsPerson(connection)) return reason.Length == 0 ? null : reason;
                    return (reason.Length == 0 ? "" : reason + " ") + loc.T("Armada tries again by itself.");
            }
        }

        /// <summary>
        /// What a working connection still lacks: permissions the app was not given, and a client secret that ends soon.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="connection">Connection.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <returns>Localized sentences, or null when nothing is lacking.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? Warning(ITextLocalizer loc, ChatConnection connection, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(connection);
            List<string> parts = new List<string>();
            if (connection.SecretExpiresUtc.HasValue && connection.SecretExpiresUtc.Value - nowUtc < _SecretNotice) parts.Add(SecretEnd(loc, connection.SecretExpiresUtc.Value));
            if (connection.MissingPermissions.Count > 0) parts.Add(loc.T("The app was not allowed everything."));
            return parts.Count == 0 ? null : String.Join(" ", parts);
        }

        /// <summary>
        /// When the client secret of a Teams connection ends.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="endsUtc">Its end.</param>
        /// <returns>Localized sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string SecretEnd(ITextLocalizer loc, DateTime endsUtc)
        {
            ArgumentNullException.ThrowIfNull(loc);
            return loc.T("The client secret ends on {{date}}.", LocalizationArgs.Of("date", loc.FormatDateTime(endsUtc)));
        }

        /// <summary>
        /// The name of a channel, its id when the service did not say one, or the words for direct messages.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="channelId">Channel id.</param>
        /// <param name="name">Name, or null.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Channel(ITextLocalizer loc, string channelId, string? name)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (channelId == ChatLink.Direct) return loc.T("Direct messages");
            return String.IsNullOrEmpty(name) ? channelId : Hash(name);
        }

        /// <summary>
        /// What a kind of link is for.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English catalog text.</returns>
        public static string Kind(ChatLinkKindEnum kind)
        {
            switch (kind)
            {
                case ChatLinkKindEnum.Office: return "Talk to an executive";
                case ChatLinkKindEnum.TeamFeed: return "Follow a team";
                case ChatLinkKindEnum.Lineage: return "Follow one piece of work";
                default: return "What needs you";
            }
        }

        /// <summary>
        /// What a link is for, with the name of whom or what it is tied to.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="link">Link.</param>
        /// <param name="employee">Name of its employee, or null.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Purpose(ITextLocalizer loc, ChatLink link, string? employee)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(link);
            string name = employee ?? link.EmployeeId ?? "-";
            string text = link.Kind == ChatLinkKindEnum.Office ? loc.T("talk to {{name}}", LocalizationArgs.Of("name", name))
                : link.Kind == ChatLinkKindEnum.TeamFeed ? loc.T("follow the team of {{name}}", LocalizationArgs.Of("name", name))
                : link.Kind == ChatLinkKindEnum.Lineage ? loc.T("follow the work \"{{name}}\"", LocalizationArgs.Of("name", link.LineageId ?? "-"))
                : loc.T("what needs you");
            // The dashboard has these words inside a sentence; here they start one.
            return Char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>
        /// Whether a link has to choose what it listens to: only a conversation in a channel does.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <returns>True when the choice matters.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the link is null.</exception>
        public static bool Listens(ChatLink link)
        {
            ArgumentNullException.ThrowIfNull(link);
            return link.Kind == ChatLinkKindEnum.Office && link.ChannelId != ChatLink.Direct;
        }

        /// <summary>
        /// The name of a linked channel, for a screen that has only the id of the link.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="linkId">Link id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Name, or null when the link is gone or may not be seen.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string?> ChannelAsync(TuiContext context, string linkId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(linkId);
            try
            {
                ChatLink? link = await context.Client.Chat.GetLinkAsync(linkId, token).ConfigureAwait(false);
                return link == null ? null : Channel(context.Loc, link.ChannelId, link.ChannelName);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        /// <summary>
        /// Which messages a link listens to.
        /// </summary>
        /// <param name="listen">Choice.</param>
        /// <returns>English catalog text.</returns>
        public static string Listen(ChatListenEnum listen)
        {
            return listen == ChatListenEnum.Everything ? "Every message" : "Only messages that mention the app";
        }

        /// <summary>
        /// How much a link shows.
        /// </summary>
        /// <param name="show">Choice.</param>
        /// <returns>English catalog text.</returns>
        public static string Show(ChatShowEnum show)
        {
            return show == ChatShowEnum.Full ? "Whole texts" : "The first lines, with a link";
        }

        /// <summary>
        /// Who may write in a linked channel.
        /// </summary>
        /// <param name="posters">Choice.</param>
        /// <returns>English catalog text.</returns>
        public static string Posters(ChatPostersEnum posters)
        {
            return posters == ChatPostersEnum.NamedPeople ? "Only these people" : "Everybody who linked an account";
        }

        /// <summary>
        /// How Teams reaches Armada.
        /// </summary>
        /// <param name="delivery">Choice.</param>
        /// <returns>English catalog text.</returns>
        public static string Delivery(ChatDeliveryEnum delivery)
        {
            return delivery == ChatDeliveryEnum.Https ? "Over https" : "Over a socket";
        }

        /// <summary>
        /// How a post stands. One that a freeze holds says so.
        /// </summary>
        /// <param name="state">State.</param>
        /// <param name="errorCode">Why it waits, or null.</param>
        /// <param name="severity">How bad it is.</param>
        /// <returns>English catalog text.</returns>
        public static string Post(ChatPostStateEnum state, string? errorCode, out StatusSeverityEnum severity)
        {
            severity = state == ChatPostStateEnum.Sent ? StatusSeverityEnum.Success : state == ChatPostStateEnum.Undelivered ? StatusSeverityEnum.Error : StatusSeverityEnum.Info;
            if (errorCode == "frozen" && (state == ChatPostStateEnum.Waiting || state == ChatPostStateEnum.Sending))
            {
                severity = StatusSeverityEnum.Warning;
                return "Held by a freeze";
            }

            switch (state)
            {
                case ChatPostStateEnum.Sent: return "Posted";
                case ChatPostStateEnum.Undelivered: return "Not delivered";
                case ChatPostStateEnum.Sending: return "Sending";
                default: return "Waiting";
            }
        }

        /// <summary>
        /// Where a message of a conversation was written, and what became of it there.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="source">Source.</param>
        /// <returns>Localized text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Source(ITextLocalizer loc, ChatMessageSource source)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(source);
            string service = Provider(source.Provider);
            string place = String.IsNullOrEmpty(source.ChannelName) ? loc.T("Written in {{service}}", LocalizationArgs.Of("service", service))
                : loc.T("Written in {{service}}, {{channel}}", LocalizationArgs.Of("service", service, "channel", Hash(source.ChannelName)));
            if (!source.DeletedUtc.HasValue && !source.EditedUtc.HasValue) return place;
            return place + " (" + loc.T(source.DeletedUtc.HasValue ? "deleted there since" : "changed there since") + "). " + loc.T("Armada keeps the text as it was first written.");
        }

        #endregion

        #region Private-Methods

        private static bool NeedsPerson(ChatConnection connection)
        {
            return _NeedsPerson.Contains(connection.LastErrorCode ?? "");
        }

        private static bool NeverCalled(ChatConnection connection)
        {
            return connection.Provider == ChatProviderEnum.Teams && connection.Delivery == ChatDeliveryEnum.Https && connection.LastEventUtc == null;
        }

        private static string Hash(string name)
        {
            return name.StartsWith('#') ? name : "#" + name;
        }

        #endregion
    }
}
