namespace Armada.Tui.Screens.ChatSetup
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Chat: the Slack workspaces and Teams bots, how they stand, and the person's own chat account.
    /// </summary>
    public class ChatConnectionsScreen : GridScreen<ChatConnection>
    {
        #region Private-Members

        private readonly ChatDialogs _Dialogs;
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">TUI services.</param>
        public ChatConnectionsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Chat", "Talk to your executives in Slack or Microsoft Teams, and follow what your employees do.", "chat", c => c.Id)
        {
            _Dialogs = new ChatDialogs(context);
            bool manage = ChatDialogs.CanManage(context);
            if (manage) Header.AddButton("Connect Slack or Microsoft Teams", OnCreate, "n");
            if (manage) Header.AddButton("Create the app in Slack", _Dialogs.SlackApp, "m");
            Header.AddButton("Link your chat account", LinkAccount, "c");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<ChatConnection>("name", "Name", c => c.Name) { Weight = 2, MinWidth = 12, Primary = true, Style = (c, t) => t.Link });
            Grid.AddColumn(new GridColumn<ChatConnection>("service", "Service", c => ChatWords.Provider(c.Provider)) { Width = 16 });
            Grid.AddColumn(new GridColumn<ChatConnection>("state", "State", c => ChatWords.State(Context.Loc, c, out _)) { Weight = 2, MinWidth = 16, Style = (c, t) => { ChatWords.State(Context.Loc, c, out StatusSeverityEnum severity); return StatusBadge.Style(severity, t); } });
            Grid.AddColumn(new GridColumn<ChatConnection>("reason", "What helps", c => ChatWords.Reason(Context.Loc, c, Context.Clock.UtcNow) ?? ChatWords.Warning(Context.Loc, c, Context.Clock.UtcNow) ?? "-") { Weight = 5, MinWidth = 20, Style = (c, t) => t.Muted });
            Grid.AddColumn(new GridColumn<ChatConnection>("seen", "Last message", c => ScreenOps.Relative(Context, c.LastEventUtc)) { Width = 13, DefaultVisible = false, Style = (c, t) => t.Muted });
            Grid.EmptyText = manage ? "No chat service is connected yet. Press n to connect Slack or Microsoft Teams." : "No chat service is connected yet. Ask an admin of your organization to do it.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ChatDialogs.ChangedEvent, Refresh);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        /// <summary>
        /// Show a code that links the person's own account to the chosen connection.
        /// </summary>
        public void LinkAccount()
        {
            if (Grid.Current != null) _Dialogs.LinkAccount(Grid.Current);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(ChatConnection row)
        {
            Context.Navigate(TabLinks.ChatConnection(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(ChatConnection row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter"), new ActionMenuItem("Link your chat account", () => _Dialogs.LinkAccount(row), "c") };
            if (ChatDialogs.CanManage(Context))
            {
                items.Add(new ActionMenuItem("Edit", () => _Dialogs.Connection(row, _ => Refresh()), "e"));
                items.Add(new ActionMenuItem(row.Enabled ? "Turn off" : "Turn on", () => _Dialogs.Switch(row, _ => Refresh()), "t"));
                items.Add(new ActionMenuItem("Remove", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(ChatConnection row)
        {
            return Context.Loc.T("Chat") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return ChatDialogs.CanManage(Context);
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            _Dialogs.Connection(null, _ => Refresh());
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return ChatDialogs.CanManage(Context) && Grid.Current != null;
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(ChatConnection row)
        {
            _Dialogs.Remove(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".account", "Link your chat account", LinkAccount, () => Grid.Current != null, "c"),
                Command(ScreenKey + ".slack", "Create the app in Slack", _Dialogs.SlackApp, CanCreate, "m"),
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) _Dialogs.Connection(Grid.Current, _ => Refresh()); }, CanDeleteRows, "e"),
                Command(ScreenKey + ".switch", "Turn on or off", () => { if (Grid.Current != null) _Dialogs.Switch(Grid.Current, _ => Refresh()); }, CanDeleteRows, "t")
            };
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<ChatConnection>> LoadAsync(GridQuery query, CancellationToken token)
        {
            ChatConnectionEnumerateRequest request = new ChatConnectionEnumerateRequest();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<ChatConnection>? page = await Context.Client.Chat.EnumerateConnectionsAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<ChatConnection>() : new GridPage<ChatConnection>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
