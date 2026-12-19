namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Peers tab (<c>/organization?tab=peers</c>): the agent systems outside Armada that may send tasks, what each
    /// may ask for, and registering, pausing and removing one. Not thread-safe.
    /// </summary>
    public class PeersScreen : GridScreen<A2APeer>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// State filter. Empty lists the peers that were not removed.
        /// </summary>
        public SelectField<string> StateFilter { get; } = new SelectField<string>();

        #endregion

        #region Private-Members

        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public PeersScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Peers", "Agent systems of others that may send tasks to your employees.", "peers", p => p.Id)
        {
            if (CanManage(context)) Header.AddButton("Register a peer", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            StateFilter.ModalHost = context.Modals;
            StateFilter.PickerTitle = "State";
            StateFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("In use")) };
            StateFilter.Options.AddRange(Enum.GetValues<A2APeerStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(StateText(s)))));
            StateFilter.SetValue("");
            StateFilter.ValueChanged += (s, e) =>
            {
                if (Grid.PageNumber == 1) Grid.Reload();
                else Grid.GoToPage(1);
            };
            Filters.Add("State", StateFilter, 14);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<A2APeer>("name", "Name", p => p.Name) { Weight = 2, MinWidth = 12, Primary = true, Style = (p, t) => t.Link });
            Grid.AddColumn(new GridColumn<A2APeer>("state", "State", p => Context.Loc.T(StateText(p.State))) { Width = 9, Style = (p, t) => p.State == A2APeerStateEnum.Active ? t.Text : t.Warning });
            Grid.AddColumn(new GridColumn<A2APeer>("scope", "May ask", p => PeerText.Scope(Context.Loc, p, NameOf)) { Weight = 4, MinWidth = 28 });
            Grid.AddColumn(new GridColumn<A2APeer>("seen", "Last call", p => p.LastSeenUtc.HasValue ? ScreenOps.Relative(Context, p.LastSeenUtc) : Context.Loc.T("Never")) { Width = 10, Style = (p, t) => t.Muted });
            Grid.AddColumn(new GridColumn<A2APeer>("rate", "Tasks an hour", p => Context.Loc.FormatNumber(p.TasksPerHour)) { Width = 13 });
            Grid.AddColumn(new GridColumn<A2APeer>("description", "Description", p => String.IsNullOrEmpty(p.Description) ? "-" : p.Description!) { Weight = 3, MinWidth = 12, DefaultVisible = false });
            Grid.EmptyText = CanManage(context)
                ? "No peer is registered. Press n to let an agent system outside Armada send tasks to employees you choose."
                : "No peer is registered. An administrator can let an agent system outside Armada send tasks to employees.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A peer's state in English words.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Label.</returns>
        public static string StateText(A2APeerStateEnum state)
        {
            return state == A2APeerStateEnum.Suspended ? "Paused" : state.ToString();
        }

        /// <summary>
        /// Whether the person may register and change peers, which the administrators of the tenant may.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>True for an administrator.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static bool CanManage(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Session.IsTenantAdmin || context.Session.IsGlobalAdmin;
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(A2APeerChange.EventType, Refresh);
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
        protected override void OnActivate(A2APeer row)
        {
            Context.Navigate("/peers/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(A2APeer row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            if (CanManage(Context) && row.State != A2APeerStateEnum.Removed)
            {
                items.Add(new ActionMenuItem("Edit", () => new PeerDialogs(Context).Open(row, Refresh), "e"));
                items.Add(new ActionMenuItem(row.State == A2APeerStateEnum.Active ? "Pause" : "Let it call again", () => new PeerDialogs(Context).Pause(row, Refresh), "p"));
                items.Add(new ActionMenuItem("Remove", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(A2APeer row)
        {
            return Context.Loc.T("Peer") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return CanManage(Context);
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            new PeerDialogs(Context).Open(null, Refresh);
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
        protected override void OnDeleteRow(A2APeer row)
        {
            new PeerDialogs(Context).Remove(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) new PeerDialogs(Context).Open(Grid.Current, Refresh); }, Changeable, "e"),
                Command(ScreenKey + ".pause", "Pause or let it call again", () => { if (Grid.Current != null) new PeerDialogs(Context).Pause(Grid.Current, Refresh); }, Changeable, "p")
            };
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return CanManage(Context) && Grid.Current != null && Grid.Current.State != A2APeerStateEnum.Removed;
        }

        private string NameOf(string id)
        {
            return Context.Names.Employee(id) ?? id;
        }

        private async Task<GridPage<A2APeer>> LoadAsync(GridQuery query, CancellationToken token)
        {
            A2APeerEnumerateRequest request = new A2APeerEnumerateRequest { State = String.IsNullOrEmpty(StateFilter.Value) ? null : Enum.Parse<A2APeerStateEnum>(StateFilter.Value) };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<A2APeer>? page = await Context.Client.A2AManagement.EnumeratePeersAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<A2APeer>() : new GridPage<A2APeer>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
