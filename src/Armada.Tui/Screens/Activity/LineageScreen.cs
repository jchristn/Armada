namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Freezes;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One lineage (route <c>/lineages/:id</c>): how much work came from one request, the missions and the lineages it caused,
    /// and what the guards did. It can be frozen and closed here. Not thread-safe.
    /// </summary>
    public class LineageScreen : EntityDetailScreen<LineageDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Lineage"; }
        }

        /// <summary>
        /// The one panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private string? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public LineageScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<LineageDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Lineages.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(LineageDetail entity, CancellationToken token)
        {
            string? id = entity.Lineage.RootEmployeeId;
            if (String.IsNullOrEmpty(id)) return;
            try
            {
                _Employee = (await Context.Client.Employees.GetAsync(id, token).ConfigureAwait(false))?.Name;
            }
            catch (ArmadaApiException)
            {
                // An employee the person may not see: the id is shown instead.
                _Employee = null;
            }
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
            AddJsonAction();
            AddAction("acts", "Agent Acts", () => Context.Navigate(TabLinks.AgentActs(null, EntityId)), () => Entity != null);
            AddAction("artifacts", "Artifacts", () => Context.Navigate(TabLinks.LineageArtifacts(EntityId)), () => Entity != null);
            AddAction("freeze", "Freeze", () => new FreezeDialogs(Context).Ask(), () => Entity != null && Entity.Hold == null && Entity.Lineage.State != LineageStateEnum.Closed);
            AddAction("freezes", "Freezes", () => Context.Navigate(TabLinks.FreezesPath), () => Entity?.Hold != null);
            AddAction("close", "Close", RequestClose, () => Entity != null && Entity.Lineage.State != LineageStateEnum.Closed);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(LineageDetail entity)
        {
            return entity.Lineage.Id;
        }

        /// <inheritdoc />
        protected override System.Collections.Generic.IEnumerable<string> HeaderStatuses(LineageDetail entity)
        {
            return new string[] { entity.Lineage.State.ToString() };
        }

        /// <inheritdoc />
        protected override void Populate(LineageDetail detail)
        {
            Lineage lineage = detail.Lineage;
            Overview.Reset();
            if (detail.Hold != null) Overview.Row("Frozen", EntityUi.Dash(detail.Hold.Reason), t => t.Warning);
            Overview.Row("Started by", T(LineageText.Root(lineage.RootKind)));
            if (!String.IsNullOrEmpty(lineage.RootEmployeeId))
                Overview.Link("Employee", _Employee ?? lineage.RootEmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(lineage.RootEmployeeId)));
            Overview.Row("Missions", EntityUi.Number(Context, detail.RootTotals.Missions));
            Overview.Row("Turns", EntityUi.Number(Context, detail.RootTotals.Turns));
            Overview.Row("Steps from the request", detail.RootTotals.HighestHop.ToString(CultureInfo.InvariantCulture));
            Overview.Row("Created", EntityUi.Date(Context, lineage.CreatedUtc));
            Overview.Row("Last activity", EntityUi.Date(Context, lineage.LastActivityUtc));
            if (!String.IsNullOrEmpty(lineage.CausedByLineageId)) Link("Caused by", lineage.CausedByLineageId, "/lineages/");
            Overview.Section("Missions");
            if (detail.Missions.Count == 0) Overview.Row("", T("None"), t => t.Muted);
            foreach (LineageMission mission in detail.Missions)
            {
                string id = mission.Id;
                Overview.Link(EnumWords.Say(Context.Loc, mission.Status.ToString()), String.IsNullOrEmpty(mission.Title) ? id : mission.Title, () => Context.Navigate("/missions/" + Uri.EscapeDataString(id)));
            }

            if (detail.Caused.Count > 0) Overview.Section("Caused");
            foreach (Lineage caused in detail.Caused) Link(T(caused.State.ToString()), caused.Id, "/lineages/");
            if (detail.GuardEvents.Count > 0) Overview.Section("Limits reached");
            foreach (GuardEvent guard in detail.GuardEvents) Overview.Row(EntityUi.When(Context, guard.CreatedUtc), guard.Detail, t => t.Warning);
        }

        #endregion

        #region Private-Methods

        private void Link(string label, string id, string path)
        {
            Overview.Link(label, id, () => Context.Navigate(path + Uri.EscapeDataString(id)));
        }

        private void RequestClose()
        {
            Context.Confirm("Close this lineage?", T("No new work starts from it. Work that runs goes on to its end."), () =>
                EntityUi.Run<Lineage?>(Context, ct => Context.Client.Lineages.CloseAsync(EntityId, ct), _ => Reload(), "The lineage could not be closed."), "Close");
        }

        #endregion
    }
}
