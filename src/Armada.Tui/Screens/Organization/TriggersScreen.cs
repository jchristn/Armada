namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Triggers: what starts work from outside a person's request. Administrators create, change, try and
    /// delete them. Not thread-safe; use on the UI thread.
    /// </summary>
    public class TriggersScreen : GridScreen<Trigger>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Kind filter.
        /// </summary>
        public SelectField<string> KindFilter { get; } = new SelectField<string>();

        #endregion

        #region Private-Members

        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public TriggersScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Triggers", "Start work when GitHub, another service or Armada itself says something happened.", "triggers", t => t.Id)
        {
            if (PeersScreen.CanManage(context)) Header.AddButton("New trigger", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            KindFilter.ModalHost = context.Modals;
            KindFilter.PickerTitle = "Listens to";
            KindFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All")) };
            foreach (TriggerKindEnum kind in Enum.GetValues<TriggerKindEnum>()) KindFilter.Options.Add(new SelectOption<string>(kind.ToString(), context.Loc.T(TriggerText.Kind(kind))));
            KindFilter.SetValue("");
            KindFilter.ValueChanged += (s, e) => Again();
            Filters.Add("Listens to", KindFilter, 16);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<Trigger>("name", "Name", t => t.Name) { Weight = 3, MinWidth = 14, Primary = true, Style = (t, c) => c.Link });
            Grid.AddColumn(new GridColumn<Trigger>("state", "State", t => Context.Loc.T(t.Enabled ? "On" : "Off")) { Width = 6, Style = (t, c) => t.Enabled ? c.Text : c.Warning });
            Grid.AddColumn(new GridColumn<Trigger>("kind", "Listens to", t => Context.Loc.T(TriggerText.Kind(t.Kind))) { Width = 13 });
            Grid.AddColumn(new GridColumn<Trigger>("does", "Does", t => Context.Loc.T(TriggerText.Target(t.TargetKind))) { Weight = 2, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<Trigger>("employee", "As", t => Context.Names.Employee(t.EmployeeId) ?? "-") { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Trigger>("last", "Last delivery", t => t.LastFiredUtc.HasValue ? ScreenOps.Relative(Context, t.LastFiredUtc) + ", " + Context.Loc.T(TriggerText.Outcome(t.LastOutcome)) : Context.Loc.T("Never")) { Weight = 2, MinWidth = 14, Style = (t, c) => TriggerText.Status(t.LastOutcome).Length == 0 ? c.Muted : StatusBadge.Style(TriggerText.Status(t.LastOutcome), c) });
            Grid.EmptyText = PeersScreen.CanManage(context)
                ? "No trigger yet. Press n to start work when a GitHub issue opens, a service posts a message or a mission fails."
                : "No trigger yet. An administrator can start work when a GitHub issue opens, a service posts a message or a mission fails.";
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
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.TriggerFired, Refresh);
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
        protected override void OnActivate(Trigger row)
        {
            Context.Navigate(TabLinks.Trigger(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Trigger row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            if (PeersScreen.CanManage(Context))
            {
                items.Add(new ActionMenuItem("Edit", () => new TriggerDialogs(Context).Open(row, _ => Refresh()), "e"));
                items.Add(new ActionMenuItem("Try it", () => new TriggerDialogs(Context).Test(row, Refresh), "t"));
                items.Add(new ActionMenuItem(row.Enabled ? "Turn off" : "Turn on", () => new TriggerDialogs(Context).Switch(row, Refresh), "p"));
                items.Add(new ActionMenuItem("Delete", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Trigger row)
        {
            return Context.Loc.T("Trigger") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return PeersScreen.CanManage(Context);
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            new TriggerDialogs(Context).Open(null, t => Context.Navigate(TabLinks.Trigger(t.Id)));
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Changeable();
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(Trigger row)
        {
            new TriggerDialogs(Context).Delete(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) new TriggerDialogs(Context).Open(Grid.Current, _ => Refresh()); }, Changeable, "e"),
                Command(ScreenKey + ".test", "Try it", () => { if (Grid.Current != null) new TriggerDialogs(Context).Test(Grid.Current, Refresh); }, Changeable, "t"),
                Command(ScreenKey + ".switch", "Turn on or off", () => { if (Grid.Current != null) new TriggerDialogs(Context).Switch(Grid.Current, Refresh); }, Changeable, "p")
            };
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return PeersScreen.CanManage(Context) && Grid.Current != null;
        }

        private async Task<GridPage<Trigger>> LoadAsync(GridQuery query, CancellationToken token)
        {
            TriggerEnumerateRequest request = new TriggerEnumerateRequest { Kind = String.IsNullOrEmpty(KindFilter.Value) ? null : Enum.Parse<TriggerKindEnum>(KindFilter.Value) };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Trigger>? page = await Context.Client.Triggers.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Trigger>() : new GridPage<Trigger>(page.Objects, page.TotalRecords);
        }

        // A filter changed: page one with the new answer.
        private void Again()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        #endregion
    }
}
