namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What Armada posted to a webhook and what came back. <c>endpoint</c> in the address names the webhook; without it the
    /// first one is shown. Not thread-safe; use on the UI thread.
    /// </summary>
    public class NotificationDeliveriesScreen : GridScreen<NotificationDelivery>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// The webhook whose deliveries are shown.
        /// </summary>
        public SelectField<string> Endpoint { get; } = new SelectField<string>();

        #endregion

        #region Private-Members

        private bool _Read = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public NotificationDeliveriesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Deliveries", "What Armada posted to a webhook, and what came back.", "notification-deliveries", d => d.Id)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Endpoint.ModalHost = context.Modals;
            Endpoint.PickerTitle = "Webhook";
            Endpoint.Placeholder = "None";
            route.Query.TryGetValue("endpoint", out string? wanted);
            Endpoint.ValueChanged += (s, e) => { if (_Read) Grid.GoToPage(1); };
            Filters.Add("Webhook", Endpoint, 24);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<NotificationDelivery>("when", "When", d => ScreenOps.Relative(Context, d.CreatedUtc)) { Width = 9, Style = (d, t) => t.Muted });
            Grid.AddColumn(new GridColumn<NotificationDelivery>("state", "State", d => Context.Loc.T(NotificationText.State(d.State))) { Width = 13, Style = (d, t) => NotificationText.Status(d.State).Length == 0 ? t.Muted : StatusBadge.Style(NotificationText.Status(d.State), t) });
            Grid.AddColumn(new GridColumn<NotificationDelivery>("event", "Event", d => d.EventName + (d.IsTest ? " (" + Context.Loc.T("test") + ")" : "")) { Weight = 3, MinWidth = 18, Primary = true });
            Grid.AddColumn(new GridColumn<NotificationDelivery>("answer", "Answer", d => d.StatusCode.HasValue ? d.StatusCode.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : EntityUi.Dash(d.Error)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<NotificationDelivery>("attempts", "Attempts", d => Context.Loc.FormatNumber(d.Attempts)) { Width = 8 });
            Grid.EmptyText = "Nothing was posted yet. Send a test message from the Webhooks section.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            ScreenOps.Run(context, () => ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => context.Client.NotificationEndpoints.EnumerateAsync(q, ct)), all =>
            {
                Endpoint.Options = all.Select(e => new SelectOption<string>(e.Id, e.Name)).ToList();
                Endpoint.SetValue(all.Find(e => e.Id == wanted)?.Id ?? all.FirstOrDefault()?.Id);
                _Read = true;
                Grid.Reload();
            }, "The list could not be loaded.", ex => Grid.SetError(ex.Message));
            Grid.SetLoading();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(NotificationDelivery row)
        {
            ScreenOps.ShowText(Context, "Delivery", new NotificationEndpointDialogs(Context).Describe(row));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(NotificationDelivery row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Read it", () => OnActivate(row), "Enter") };
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(NotificationDelivery row)
        {
            return Context.Loc.T("Delivery") + ": " + row.EventName;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<NotificationDelivery>> LoadAsync(GridQuery query, CancellationToken token)
        {
            if (String.IsNullOrEmpty(Endpoint.Value)) return new GridPage<NotificationDelivery>();
            NotificationDeliveryQuery request = new NotificationDeliveryQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<NotificationDelivery>? page = await Context.Client.NotificationEndpoints.EnumerateDeliveriesAsync(Endpoint.Value, request, token).ConfigureAwait(false);
            return page == null ? new GridPage<NotificationDelivery>() : new GridPage<NotificationDelivery>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
