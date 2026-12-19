namespace Armada.Tui.Screens.Admin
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
    /// The addresses Armada posts to when something happens. Not thread-safe; use on the UI thread.
    /// </summary>
    public class NotificationEndpointsScreen : GridScreen<NotificationEndpoint>
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public NotificationEndpointsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Webhooks", "Where Armada posts a message when something happens, such as a chat or a pager.", "notification-endpoints", e => e.Id)
        {
            Header.AddButton("New webhook", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<NotificationEndpoint>("name", "Name", e => e.Name) { Weight = 2, MinWidth = 12, Primary = true, Style = (e, t) => t.Link });
            Grid.AddColumn(new GridColumn<NotificationEndpoint>("state", "State", e => Context.Loc.T(e.Active ? "On" : "Off")) { Width = 6, Style = (e, t) => e.Active ? t.Text : t.Warning });
            Grid.AddColumn(new GridColumn<NotificationEndpoint>("events", "Hears about", e => NotificationText.Events(Context.Loc, e.Events)) { Weight = 3, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<NotificationEndpoint>("severity", "How much", e => Context.Loc.T(NotificationText.From(e.MinSeverity))) { Width = 20 });
            Grid.AddColumn(new GridColumn<NotificationEndpoint>("url", "Address", e => e.Url) { Weight = 3, MinWidth = 16, Style = (e, t) => t.Muted });
            Grid.EmptyText = "No webhook yet. Press n to post to a chat, a pager or a script when something happens.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(NotificationEndpoint row)
        {
            Context.Navigate(TabLinks.NotificationsPath + "&section=deliveries&endpoint=" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(NotificationEndpoint row)
        {
            NotificationEndpointDialogs dialogs = new NotificationEndpointDialogs(Context);
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("What it was sent", () => OnActivate(row), "Enter"),
                new ActionMenuItem("Edit", () => dialogs.Open(row, Refresh), "e"),
                new ActionMenuItem("Send a test message", () => dialogs.Test(row, Refresh), "t"),
                new ActionMenuItem(row.Active ? "Turn off" : "Turn on", () => dialogs.Switch(row, Refresh), "p"),
                new ActionMenuItem("New signing secret", () => dialogs.Rotate(row, Refresh), "s"),
                new ActionMenuItem("Delete", () => OnDeleteRow(row), "Del") { Destructive = true }
            };
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(NotificationEndpoint row)
        {
            return Context.Loc.T("Webhook") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            new NotificationEndpointDialogs(Context).Open(null, Refresh);
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Grid.Current != null;
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(NotificationEndpoint row)
        {
            new NotificationEndpointDialogs(Context).Delete(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Act("edit", "Edit", (d, e) => d.Open(e, Refresh), "e"),
                Act("test", "Send a test message", (d, e) => d.Test(e, Refresh), "t"),
                Act("switch", "Turn on or off", (d, e) => d.Switch(e, Refresh), "p"),
                Act("rotate", "New signing secret", (d, e) => d.Rotate(e, Refresh), "s")
            };
        }

        #endregion

        #region Private-Methods

        private ArmadaCommand Act(string id, string title, Action<NotificationEndpointDialogs, NotificationEndpoint> act, string gesture)
        {
            return Command(ScreenKey + "." + id, title, () => { if (Grid.Current != null) act(new NotificationEndpointDialogs(Context), Grid.Current); }, () => Grid.Current != null, gesture);
        }

        private async Task<GridPage<NotificationEndpoint>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<NotificationEndpoint>? page = await Context.Client.NotificationEndpoints.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<NotificationEndpoint>() : new GridPage<NotificationEndpoint>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
