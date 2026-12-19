namespace Armada.Tui.Screens.ChatSetup
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One chat connection: how it stands, its channels, the linked people and the last messages.
    /// </summary>
    public class ChatConnectionScreen : EntityDetailScreen<ChatConnection>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Chat connection"; }
        }

        /// <summary>How it stands. Never null.</summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>Linked channels. Never null.</summary>
        public ArmadaGrid<ChatLink> Links { get; } = new ArmadaGrid<ChatLink>(l => l.Id);

        /// <summary>Linked accounts. Never null.</summary>
        public ArmadaGrid<ChatPerson> People { get; } = new ArmadaGrid<ChatPerson>(p => p.Id);

        /// <summary>Last posts. Never null.</summary>
        public ArmadaGrid<ChatPost> Posts { get; } = new ArmadaGrid<ChatPost>(p => p.Id);

        #endregion

        #region Private-Members

        private readonly ChatDialogs _Dialogs;
        private IDisposable? _Changes = null;
        private Dictionary<string, string> _Channels = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route with the connection's id.</param>
        /// <param name="context">TUI services.</param>
        public ChatConnectionScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new ChatDialogs(context);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ChatDialogs.ChangedEvent, Reload);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<ChatConnection?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Chat.GetConnectionAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("account", "Link Your Account", () => _Dialogs.LinkAccount(Entity!, Reload), () => Entity != null, "c");
            AddAction("link", "Link a Channel", () => _Dialogs.Link(Entity!, null, Reload), Changeable, "n");
            AddAction("test", "Test Channel", () => _Dialogs.Test(Links.Current!, Reload), OnLink, "k");
            AddAction("change-link", "Change Channel", () => _Dialogs.Link(Entity!, Links.Current, Reload), OnLink, "w");
            AddAction("switch-link", "Channel On or Off", () => _Dialogs.Switch(Links.Current!, Reload), OnLink, "o");
            AddAction("remove-link", "Remove Channel", () => _Dialogs.Remove(Links.Current!, Reload), OnLink, "x");
            AddAction("unlink", "Unlink Account", () => _Dialogs.Unlink(People.Current!, Reload), () => Entity != null && ActivePanel == "people" && People.Current != null, "x");
            AddAction("package", "App Package", () => _Dialogs.TeamsApp(Entity!), () => Changeable() && Entity!.Provider == ChatProviderEnum.Teams, "m");
            AddAction("edit", "Edit", () => _Dialogs.Connection(Entity, _ => Reload()), Changeable, "e");
            AddAction("switch", "Turn On or Off", () => _Dialogs.Switch(Entity!, _ => Reload()), Changeable, "t");
            AddAction("remove", "Remove", () => _Dialogs.Remove(Entity!, () => Context.Navigate(TabLinks.ChatPath)), Changeable, "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            bool manage = ChatDialogs.CanManage(Context);
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "State", Overview);

            Prepare(Links, manage ? "No channel yet. Link one to talk to an executive there, or to follow work." : "No channel yet. Ask an admin of your organization to do it.");
            Links.AddColumn(new GridColumn<ChatLink>("channel", "Channel", l => ChatWords.Channel(Context.Loc, l.ChannelId, l.ChannelName) + (l.Enabled ? "" : " (" + T("Off") + ")")) { Weight = 2, MinWidth = 14, Primary = true, Style = (l, t) => l.Enabled ? t.Link : t.Muted });
            Links.AddColumn(new GridColumn<ChatLink>("purpose", "What it is for", l => ChatWords.Purpose(Context.Loc, l, Context.Names.Employee(l.EmployeeId))) { Weight = 3, MinWidth = 16 });
            Links.AddColumn(new GridColumn<ChatLink>("listen", "It listens to", l => ChatWords.Listens(l) ? T(ChatWords.Listen(l.Listen)) : "-") { Weight = 4, MinWidth = 14 });
            Links.AddColumn(new GridColumn<ChatLink>("wake", "Outsiders may wake it", l => ChatWords.Listens(l) ? T(l.OutsidersMayWake ? "Yes" : "No") : "-") { Width = 22, Style = (l, t) => l.OutsidersMayWake ? t.Warning : t.Muted });
            Links.AddColumn(new GridColumn<ChatLink>("answers", "Answered in chat", l => l.Kind == ChatLinkKindEnum.NeedsYou ? ChatWords.Answers(Context.Loc, l) : "-") { Weight = 3, MinWidth = 14 });
            Links.AddColumn(new GridColumn<ChatLink>("show", "It shows", l => T(ChatWords.Show(l.Show))) { Weight = 3, MinWidth = 14, DefaultVisible = false });
            Links.AddColumn(new GridColumn<ChatLink>("outside", "Outside people", l => T(l.HasOutsidePeople ? "Yes" : "No")) { Width = 15, DefaultVisible = false, Style = (l, t) => l.HasOutsidePeople ? t.Warning : t.Muted });
            Links.Activated += (s, l) =>
            {
                if (manage) _Dialogs.Link(Entity!, l, Reload);
            };
            Links.Loader = async (query, token) =>
            {
                ChatLinkEnumerateRequest request = new ChatLinkEnumerateRequest { ConnectionId = EntityId };
                request.CopyPagingFrom(query.Paging);
                return Page(await Context.Client.Chat.EnumerateLinksAsync(request, token).ConfigureAwait(false));
            };
            AddPanel("channels", "Channels", Links);

            Prepare(People, "Link your chat account. Until then, Armada treats what you write there as text from a stranger.");
            People.AddColumn(new GridColumn<ChatPerson>("account", "Chat account", p => p.AccountName ?? p.AccountId) { Weight = 2, MinWidth = 14, Primary = true });
            People.AddColumn(new GridColumn<ChatPerson>("user", "Person in Armada", p => Context.Names.Person(p.UserId) ?? p.UserId) { Weight = 2, MinWidth = 14 });
            People.AddColumn(new GridColumn<ChatPerson>("seen", "Last seen", p => p.LastSeenUtc.HasValue ? ScreenOps.Relative(Context, p.LastSeenUtc) : T("Never")) { Width = 14, Style = (p, t) => t.Muted });
            People.Loader = async (query, token) =>
            {
                ChatPersonEnumerateRequest request = new ChatPersonEnumerateRequest { ConnectionId = EntityId };
                request.CopyPagingFrom(query.Paging);
                return Page(await Context.Client.Chat.EnumeratePeopleAsync(request, token).ConfigureAwait(false));
            };
            AddPanel("people", "People", People);

            if (!manage) return;
            Prepare(Posts, "Armada has posted nothing yet. Test a channel to try it.");
            Posts.AddColumn(new GridColumn<ChatPost>("created", "Time", p => ScreenOps.Relative(Context, p.CreatedUtc)) { Width = 14, Style = (p, t) => t.Muted });
            Posts.AddColumn(new GridColumn<ChatPost>("channel", "Channel", p => p.LinkId != null && _Channels.TryGetValue(p.LinkId, out string? name) ? name : ChatWords.Channel(Context.Loc, p.ChannelId, null)) { Weight = 2, MinWidth = 12 });
            Posts.AddColumn(new GridColumn<ChatPost>("state", "State", p => T(ChatWords.Post(p.State, p.ErrorCode, out _))) { Width = 14, Style = (p, t) => { ChatWords.Post(p.State, p.ErrorCode, out StatusSeverityEnum severity); return StatusBadge.Style(severity, t); } });
            Posts.AddColumn(new GridColumn<ChatPost>("text", "Text", p => p.State != ChatPostStateEnum.Sent && !String.IsNullOrEmpty(p.Error) ? T(p.Error) : Said(p).Replace("**", "", StringComparison.Ordinal)) { Weight = 5, MinWidth = 20, Primary = true });
            Posts.Activated += (s, p) => ScreenOps.ShowText(Context, "Message", Said(p) + (String.IsNullOrEmpty(p.Error) ? "" : "\n\n" + T(p.Error)));
            Posts.Loader = async (query, token) =>
            {
                ChatPostEnumerateRequest request = new ChatPostEnumerateRequest { ConnectionId = EntityId };
                request.CopyPagingFrom(query.Paging);
                return Page(await Context.Client.Chat.EnumeratePostsAsync(request, token).ConfigureAwait(false));
            };
            AddPanel("messages", "Last messages", Posts);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(ChatConnection entity, CancellationToken token)
        {
            Dictionary<string, string> channels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ChatLink link in await ArmadaPaging.ReadAllAsync(new ChatLinkEnumerateRequest { ConnectionId = entity.Id }, (q, ct) => Context.Client.Chat.EnumerateLinksAsync(q, ct), 20, token).ConfigureAwait(false))
                channels[link.Id] = ChatWords.Channel(Context.Loc, link.ChannelId, link.ChannelName);
            _Channels = channels;
        }

        /// <inheritdoc />
        protected override string HeaderTitle(ChatConnection entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override void Populate(ChatConnection connection)
        {
            string state = ChatWords.State(Context.Loc, connection, out StatusSeverityEnum severity);
            string? reason = ChatWords.Reason(Context.Loc, connection, Context.Clock.UtcNow);
            Overview.Reset();
            Overview.Row("State", state, t => StatusBadge.Style(severity, t));
            if (reason != null) Overview.Row("What helps", reason);
            Overview.Row("Service", ChatWords.Provider(connection.Provider));
            if (!String.IsNullOrEmpty(connection.WorkspaceName)) Overview.Row("Workspace", connection.WorkspaceName);
            if (connection.Provider == ChatProviderEnum.Teams)
            {
                Overview.Row("How Teams reaches Armada", T(ChatWords.Delivery(connection.Delivery)));
                Overview.Row("Directory (tenant) ID", EntityUi.Dash(connection.WorkspaceId), t => t.Code);
                Overview.Row("Application (client) ID", EntityUi.Dash(connection.AppId), t => t.Code);
            }

            if (connection.SecretExpiresUtc.HasValue) Overview.Row("Client secret", ChatWords.SecretEnd(Context.Loc, connection.SecretExpiresUtc.Value), t => ChatWords.Warning(Context.Loc, connection, Context.Clock.UtcNow) == null ? t.Text : t.Warning);
            if (connection.InboundPath != null)
            {
                Overview.Row("The messaging endpoint of the bot", connection.InboundPath, t => t.Code);
                Overview.Row("", T("Put the public https address of this Admiral before it."), t => t.Muted);
            }

            Overview.Row("Credentials", T(connection.HasCredentials ? "In the vault" : "Missing. Enter them again with Edit."), t => connection.HasCredentials ? t.Text : t.Error);
            if (connection.MissingPermissions.Count > 0) Overview.Row("", T("The app was not allowed everything. What does not work without it:"), t => t.Warning);
            foreach (ChatMissingPermission missing in connection.MissingPermissions) Overview.Row(missing.Permission, T(missing.Effect));
            Overview.Row("Last message", connection.LastEventUtc.HasValue ? EntityUi.Date(Context, connection.LastEventUtc) : T("None yet"));
            Overview.Row("Created", EntityUi.Date(Context, connection.CreatedUtc));
            Overview.Row("ID", connection.Id, t => t.Code);
            Links.Reload();
            People.Reload();
            if (ChatDialogs.CanManage(Context)) Posts.Reload();
        }

        #endregion

        #region Private-Methods

        // An employee's post stands in the channel under its name.
        private static string Said(ChatPost post)
        {
            return String.IsNullOrEmpty(post.AuthorName) ? post.Text : post.AuthorName + ": " + post.Text;
        }

        private bool Changeable()
        {
            return Entity != null && ChatDialogs.CanManage(Context);
        }

        private bool OnLink()
        {
            return Changeable() && ActivePanel == "channels" && Links.Current != null;
        }

        private void Prepare<T>(ArmadaGrid<T> grid, string empty) where T : class
        {
            grid.Dispatcher = Context.Dispatcher;
            grid.ModalHost = Context.Modals;
            grid.MultiSelect = false;
            grid.EmptyText = empty;
        }

        private static GridPage<T> Page<T>(EnumerationResult<T>? page) where T : class
        {
            return page == null ? new GridPage<T>() : new GridPage<T>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
