namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Freezes;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Guards;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One lineage (route <c>/lineages/:id</c>): how much work came from one request, the missions and the lineages it caused,
    /// and what the guards did; the Timeline panel shows who did what when. It can be frozen and closed here. Not thread-safe.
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
        /// The figures of the lineage and what it caused.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// What happened, oldest first.
        /// </summary>
        public LineageTimelineView Timeline { get; } = new LineageTimelineView();

        #endregion

        #region Private-Members

        private const int _MostEntries = 500;
        private EnumerationResult<LineageTimelineEntry>? _Entries = null;
        private string? _Employee = null;
        private GuardsInForce? _Guards = null;
        private LineageRetrospective? _Retrospective = null;
        private EnumerationResult<Finding>? _Findings = null;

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
            _Guards = await TryAsync(() => Context.Client.Guards.ExplainAsync(null, null, EntityId, token)).ConfigureAwait(false);
            _Retrospective = await TryAsync(() => Context.Client.Lineages.GetRetrospectiveAsync(EntityId, token)).ConfigureAwait(false);
            _Findings = await TryAsync(() => Context.Client.Findings.EnumerateAsync(new FindingEnumerateRequest { LineageId = EntityId, MaxResults = LineageFeedback.MaxFindings }, token)).ConfigureAwait(false);
            _Entries = await TryAsync(() => Context.Client.Lineages.EnumerateTimelineAsync(EntityId, new ArmadaPageQuery { MaxResults = _MostEntries }, token)).ConfigureAwait(false);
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
            Timeline.Activated += (s, entry) => Open(entry);
            AddPanel("timeline", "Timeline", Timeline);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddJsonAction();
            AddAction("feedback", "Feedback", () => Context.Navigate(FeedbackLinks.Feedback("findings", EntityId)), () => _Findings?.TotalRecords > 0, "b");
            AddAction("trips", "Limits Reached", () => Context.Navigate(FeedbackLinks.Trips(EntityId)), () => Entity?.GuardEvents.Count > 0, "l");
            AddAction("acts", "Agent Acts", () => Context.Navigate(TabLinks.AgentActs(null, EntityId)), () => Entity != null);
            AddAction("artifacts", "Artifacts", () => Context.Navigate(TabLinks.LineageArtifacts(EntityId)), () => Entity != null);
            AddAction("freeze", "Freeze", () => new FreezeDialogs(Context).Ask(), () => Entity != null && Entity.Hold == null && Entity.Lineage.State != LineageStateEnum.Closed);
            AddAction("freezes", "Freezes", () => Context.Navigate(TabLinks.FreezesPath), () => Entity?.Hold != null);
            AddAction("close", "Close", RequestClose, () => Entity != null && Entity.Lineage.State != LineageStateEnum.Closed);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(LineageDetail entity)
        {
            return LineageText.Title(Context.Loc, entity.Lineage);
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
            Timeline.SetEntries(_Entries?.Objects, _Entries?.TotalRecords ?? 0, Context.Clock.UtcNow);
            LineageFeedback.Hold(Context, Overview, detail);
            LineageFeedback.Counters(Context, Overview, _Guards);
            Overview.Row("Started by", T(LineageText.Root(lineage.RootKind)));
            if (!String.IsNullOrEmpty(lineage.RootEmployeeId))
                Overview.Link("Employee", _Employee ?? lineage.RootEmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(lineage.RootEmployeeId)));
            Overview.Row("Missions", EntityUi.Number(Context, detail.RootTotals.Missions));
            Overview.Row("Turns", EntityUi.Number(Context, detail.RootTotals.Turns));
            if (GuardText.Counters(Context.Loc, _Guards).Count == 0) Overview.Row("Steps from the request", detail.RootTotals.HighestHop.ToString(CultureInfo.InvariantCulture));
            Overview.Row("ID", lineage.Id, t => t.Code);
            Overview.Row("Created", EntityUi.Date(Context, lineage.CreatedUtc));
            Overview.Row("Last activity", EntityUi.Date(Context, lineage.LastActivityUtc));
            if (!String.IsNullOrEmpty(lineage.CausedByLineageId)) Link("Caused by", lineage.CausedByLineageId, "/lineages/");
            LineageFeedback.Findings(Context, Overview, EntityId, _Findings);
            LineageFeedback.Retrospective(Context, Overview, _Retrospective);
            Overview.Section("Missions");
            if (detail.Missions.Count == 0) Overview.Row("", T("None"), t => t.Muted);
            foreach (LineageMission mission in detail.Missions)
            {
                string id = mission.Id;
                Overview.Link(EnumWords.Say(Context.Loc, mission.Status.ToString()), String.IsNullOrEmpty(mission.Title) ? id : mission.Title, () => Context.Navigate("/missions/" + Uri.EscapeDataString(id)));
            }

            if (detail.Caused.Count > 0) Overview.Section("Caused");
            foreach (Lineage caused in detail.Caused) Overview.Link(T(caused.State.ToString()), LineageText.Title(Context.Loc, caused), () => Context.Navigate("/lineages/" + Uri.EscapeDataString(caused.Id)));
            if (detail.GuardEvents.Count > 0) Overview.Section("Limits reached");
            foreach (GuardEvent guard in detail.GuardEvents) Overview.Link(EntityUi.When(Context, guard.CreatedUtc), GuardText.Trip(Context.Loc, guard.Guard, guard.Used, guard.Limit), () => GuardTripsScreen.Show(Context, guard));
        }

        #endregion

        #region Private-Methods

        // What the person may not see, or an older server does not know, is left out of the page.
        private static async Task<TResult?> TryAsync<TResult>(Func<Task<TResult?>> read) where TResult : class
        {
            try
            {
                return await read().ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        private void Open(LineageTimelineEntry entry)
        {
            switch (entry.Kind)
            {
                case LineageTimelineKindEnum.Mission:
                    Context.Navigate("/missions/" + Uri.EscapeDataString(entry.Id));
                    return;
                case LineageTimelineKindEnum.Finding:
                    Context.Navigate(FeedbackLinks.Finding(entry.Id));
                    return;
                case LineageTimelineKindEnum.Escalation:
                    Context.Navigate(FeedbackLinks.Escalation(entry.Id));
                    return;
                case LineageTimelineKindEnum.Guard:
                    Context.Navigate(FeedbackLinks.Trips(entry.LineageId));
                    return;
                default:
                    // A turn and an act have no page of their own: the employee it belongs to is the closest one.
                    if (!String.IsNullOrEmpty(entry.EmployeeId)) Context.Navigate("/employees/" + Uri.EscapeDataString(entry.EmployeeId));
                    return;
            }
        }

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
