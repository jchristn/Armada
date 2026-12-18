namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One peer (<c>/peers/{id}</c>): who it is, which employees it reaches now, which of its scope are closed, and its rates.
    /// </summary>
    public class PeerScreen : EntityDetailScreen<A2APeer>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Peer"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private List<Employee>? _Employees = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public PeerScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<A2APeer?> FetchAsync(CancellationToken token)
        {
            return Context.Client.A2AManagement.GetPeerAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(A2APeer entity, CancellationToken token)
        {
            try
            {
                _Employees = await PeerDialogs.EmployeesAsync(Context.Client, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // The scope is shown by id, and what it reaches is left out.
                _Employees = null;
            }
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { A2APeerChange.EventType }; }
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("edit", "Edit", () => new PeerDialogs(Context).Open(Entity, Reload), Changeable, "e");
            AddAction("pause", "Pause", () => { if (Entity != null) new PeerDialogs(Context).Pause(Entity, Reload); }, () => Changeable() && Entity?.State == A2APeerStateEnum.Active, "p");
            AddAction("resume", "Let it call again", () => { if (Entity != null) new PeerDialogs(Context).Pause(Entity, Reload); }, () => Changeable() && Entity?.State == A2APeerStateEnum.Suspended, "r");
            AddAction("remove", "Remove", () => { if (Entity != null) new PeerDialogs(Context).Remove(Entity, Reload); }, Changeable, "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(A2APeer entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(A2APeer entity)
        {
            return new[] { PeersScreen.StateText(entity.State) };
        }

        /// <inheritdoc />
        protected override void Populate(A2APeer peer)
        {
            Overview.Reset();
            Overview.Row("Description", EntityUi.Dash(peer.Description));
            Overview.Row("Duties it may ask for", peer.Duties.Count == 0 ? T("None") : DutyText.Names(peer.Duties, T));
            Overview.Row("Rates", PeerText.Rates(Context.Loc, peer.TasksPerHour, peer.TasksAtOnce, peer.TasksPerDay));
            Overview.Row("Last call", peer.LastSeenUtc.HasValue ? EntityUi.Date(Context, peer.LastSeenUtc) : T("Never"));
            Overview.Row("Credential", EntityUi.Dash(peer.CredentialPreview), t => t.Code);
            Overview.Row("Registered by", Context.Names.Person(peer.CreatedByUserId) ?? "-");
            Overview.Row("Created", EntityUi.Date(Context, peer.CreatedUtc));
            Overview.Row("ID", peer.Id, t => t.Code);
            if (_Employees == null)
            {
                Overview.Section("Employees it may ask");
                foreach (string id in peer.Employees) Employee(Context.Names.Employee(id) ?? id, id, "");
                return;
            }

            List<Employee> covered = _Employees.Where(e => ExposureText.InScope(e, peer.Employees, peer.Duties)).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            Overview.Section("Employees it can send tasks to");
            List<Employee> open = peer.State == A2APeerStateEnum.Active ? covered.Where(e => e.Exposure != EmployeeExposureEnum.None).ToList() : new List<Employee>();
            if (open.Count == 0) Overview.Row("", T(peer.State == A2APeerStateEnum.Active ? "None yet. Open an employee of its scope to the outside on the employee's page." : "None while it cannot call."), t => t.Muted);
            foreach (Employee employee in open) Employee(employee.Name, employee.Id, T(ExposureText.Name(employee.Exposure)));
            List<Employee> closed = covered.Where(e => e.Exposure == EmployeeExposureEnum.None).ToList();
            if (closed.Count == 0) return;
            Overview.Section("In its scope, but closed to the outside");
            foreach (Employee employee in closed) Employee(employee.Name, employee.Id, T("Nobody"));
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return PeersScreen.CanManage(Context) && Entity != null && Entity.State != A2APeerStateEnum.Removed;
        }

        private void Employee(string name, string id, string reach)
        {
            Overview.Link(name, reach.Length > 0 ? reach : id, () => Context.Navigate("/employees/" + Uri.EscapeDataString(id)));
        }

        #endregion
    }
}
