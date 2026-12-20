namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Plan review (<c>/plans/{id}</c>, the id of the Plan stage mission): every slice with its employee, captain, tier,
    /// estimate and fit, why the selected one fits or not, and giving a slice to somebody else before the plan is dispatched.
    /// Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class PlanReviewScreen : EntityDetailScreen<PlanFitReport>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Plan|work"; }
        }

        /// <summary>
        /// What the check of the whole plan found.
        /// </summary>
        public TextBlock Summary { get; } = new TextBlock();

        /// <summary>
        /// The slices.
        /// </summary>
        public ArmadaGrid<SliceFit> Slices { get; } = new ArmadaGrid<SliceFit>(s => s.Slice.ToString(CultureInfo.InvariantCulture));

        /// <summary>
        /// The selected slice.
        /// </summary>
        public LinkDetailView Detail { get; } = new LinkDetailView();

        /// <summary>
        /// The plan itself.
        /// </summary>
        public LinkDetailView Plan { get; } = new LinkDetailView();

        /// <summary>
        /// The Plan stage mission, or null when it could not be read.
        /// </summary>
        public Mission? Mission { get; private set; } = null;

        #endregion

        #region Private-Members

        private Dictionary<string, string> _Captains = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> _Employees = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> _Logins = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public PlanReviewScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Name of a captain, or null when it is not known.
        /// </summary>
        /// <param name="id">Captain id.</param>
        /// <returns>Name.</returns>
        public string? CaptainName(string id)
        {
            return id != null && _Captains.TryGetValue(id, out string? name) ? name : null;
        }

        /// <summary>
        /// Show a report the server returned for a change, with the fit it has now.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is null.</exception>
        public void Apply(PlanFitReport report)
        {
            Entity = report ?? throw new ArgumentNullException(nameof(report));
            Populate(report);
        }

        /// <summary>
        /// Whether a slice can still be given to somebody else: an administrator, before the plan is dispatched or stopped.
        /// </summary>
        /// <returns>True when the server would take a change.</returns>
        public bool CanChange()
        {
            return (Context.Session.IsTenantAdmin || Context.Session.IsGlobalAdmin) && Entity != null && !IsClosed();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override int MaxActionLines(int height)
        {
            return height < 24 ? 1 : base.MaxActionLines(height);
        }

        /// <inheritdoc />
        protected override Task<PlanFitReport?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Envelopes.ReadFitAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(PlanFitReport entity, CancellationToken token)
        {
            Task<List<Captain>> captains = EntityLookups.CaptainsAsync(Context.Client, token);
            Task<List<Employee>> employees = EntityLookups.EmployeesAsync(Context.Client, token);
            try
            {
                Mission = await Context.Client.Missions.GetAsync(EntityId, token).ConfigureAwait(false);
                EnumerationResult<RuntimeLogin>? logins = await Context.Client.RuntimeLogins.ListAsync(new RuntimeLoginQuery { MaxResults = 1000 }, token).ConfigureAwait(false);
                _Logins = (logins?.Objects ?? new List<RuntimeLogin>()).GroupBy(l => l.Id).ToDictionary(g => g.Key, g => RuntimeLoginText.Identity(g.First()), StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                // Ids stand in for the names, and the server refuses a change that comes too late.
            }

            _Employees = (await employees.ConfigureAwait(false)).GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            _Captains = (await captains.ConfigureAwait(false)).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { "mission.changed" }; }
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("change", "Change Who Does It", Change, () => ActivePanel == "slices" && CanChange() && Slices.Current != null, "w");
            AddAction("employee", "Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(Slices.Current!.EmployeeId!)), () => ActivePanel == "slices" && !String.IsNullOrEmpty(Slices.Current?.EmployeeId), "o");
            AddAction("mission", "Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(EntityId)), () => Entity != null, "m");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Summary.Translate = false;
            Summary.Style = t => Entity == null ? t.Muted : StatusBadge.Style(PlanSliceText.Severity(Entity), t);
            Slices.Dispatcher = Context.Dispatcher;
            Slices.ModalHost = Context.Modals;
            Slices.MultiSelect = false;
            Slices.ShowPagingBar = false;
            Slices.PageSize = 250;
            Slices.EmptyText = "This plan has no slices.";
            Slices.AddColumn(new GridColumn<SliceFit>("slice", "#", s => s.Slice.ToString(CultureInfo.InvariantCulture)) { Width = 3, Pinned = true });
            Slices.AddColumn(new GridColumn<SliceFit>("title", "Slice", s => TitleOf(s)) { Weight = 4, MinWidth = 14, Primary = true });
            // The mark is never cut, in any language: it is what the person looks for.
            int mark = Math.Max(11, Enum.GetValues<SliceFitResultEnum>().Max(r => TextCells.Width(T(PlanSliceText.ShortFit(r)))));
            Slices.AddColumn(new GridColumn<SliceFit>("fit", "Fit", s => T(PlanSliceText.Fit(s.Result))) { Width = 23, CompactWidth = mark, CompactValue = s => T(PlanSliceText.ShortFit(s.Result)), Style = (s, t) => StatusBadge.Style(PlanSliceText.Severity(s.Result), t) });
            Slices.AddColumn(new GridColumn<SliceFit>("employee", "Who", s => PlanSliceText.Who(Context.Loc, s)) { Weight = 2, MinWidth = 9 });
            Slices.AddColumn(new GridColumn<SliceFit>("captain", "Captain", CaptainOf) { Weight = 2, MinWidth = 9 });
            Slices.AddColumn(new GridColumn<SliceFit>("tier", "Tier", s => s.Tier.HasValue ? T(s.Tier.Value.ToString()) : "-") { Width = 8 });
            Slices.AddColumn(new GridColumn<SliceFit>("estimate", "Estimate", s => EntityUi.Dash(PlanSliceText.Estimate(Context.Loc, s, true))) { Width = 18, CompactWidth = 16 });
            Slices.CursorChanged += (sender, row) => ShowSlice(row);
            Slices.Activated += (sender, row) => { if (CanChange()) Change(); };
            Detail.CopyRequested += (sender, value) => Context.Clipboard.Copy(value, "Value");
            Plan.CopyRequested += (sender, value) => Context.Clipboard.Copy(value, "Value");
            StackPanel slices = new StackPanel();
            slices.Add(Summary, 1);
            slices.Add(Slices);
            slices.Add(Detail);
            AddPanel("slices", "Slices", slices);
            AddPanel("plan", "Whole plan", Plan);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(PlanFitReport entity)
        {
            return String.IsNullOrEmpty(Mission?.Title) ? T("Plan Review") : Mission.Title;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(PlanFitReport entity)
        {
            return Mission == null ? Array.Empty<string>() : new[] { Mission.FanOutCompletedUtc.HasValue ? "Dispatched" : Mission.Status.ToString() };
        }

        /// <inheritdoc />
        protected override void Populate(PlanFitReport report)
        {
            int count = PlanSliceText.OtherFindings(report).Count + report.ContractErrors.Count;
            string summary = StatusBadge.Marker(PlanSliceText.Severity(report)) + " " + PlanSliceText.Summary(Context.Loc, report);
            if (count > 0) summary += ". " + T(count == 1 ? "1 other problem" : "{{count}} other problems", LocalizationArgs.Of("count", Context.Loc.FormatNumber(count)));
            Summary.Text = summary;
            int selected = Slices.CursorIndex;
            Slices.SetLocalRows(report.Slices);
            if (selected > 0) Slices.MoveCursor(Math.Min(selected, report.Slices.Count - 1));
            ShowSlice(Slices.Current);
            ShowPlan(report);
        }

        #endregion

        #region Private-Methods

        private bool IsClosed()
        {
            return Mission != null && (Mission.FanOutCompletedUtc.HasValue || Mission.Status == MissionStatusEnum.Failed || Mission.Status == MissionStatusEnum.Cancelled);
        }

        private string TitleOf(SliceFit slice)
        {
            return String.IsNullOrEmpty(slice.Title) ? T("Slice {{number}}", LocalizationArgs.Of("number", slice.Slice)) : slice.Title;
        }

        private string CaptainOf(SliceFit slice)
        {
            return PlanSliceText.Captain(Context.Loc, slice.CaptainTarget, CaptainName, id => _Logins.TryGetValue(id, out string? label) ? label : null);
        }

        private void Change()
        {
            SliceFit? slice = Slices.Current;
            if (slice != null && CanChange()) new PlanReviewDialogs(Context).Change(EntityId, slice, CaptainOf(slice), Apply);
        }

        private void ShowSlice(SliceFit? slice)
        {
            Detail.Reset(false);
            PlanFitReport? report = Entity;
            if (slice == null || report == null) return;
            bool first = true;
            foreach (string sentence in PlanSliceText.Sentences(Context.Loc, slice))
            {
                StatusSeverityEnum severity = PlanSliceText.Severity(slice.Result);
                if (first) Detail.Row(T(PlanSliceText.Fit(slice.Result)), sentence, t => StatusBadge.Style(severity, t));
                else Detail.Row("", sentence);
                first = false;
            }

            foreach (PlanSliceFinding finding in PlanSliceText.OtherFindings(report).Where(f => f.Slice == slice.Slice)) Detail.Row("Problem", finding.Message, t => t.Error);
            Detail.Link("Who", PlanSliceText.Who(Context.Loc, slice) + " (" + DutyText.Name(slice.Duty, T) + ")", String.IsNullOrEmpty(slice.EmployeeId) ? null : () => Context.Navigate("/employees/" + Uri.EscapeDataString(slice.EmployeeId)));
            Detail.Row("Chosen by", T(PlanSliceText.ChosenBy(slice.ChosenBy)));
            Detail.Row("Captain", CaptainOf(slice));
            Detail.Row("Tier", slice.Tier.HasValue ? T(slice.Tier.Value.ToString()) + (slice.TierFromEnvelope ? " (" + T("the lowest tier that fits") + ")" : "") : T("Any"));
            Detail.Row("Expected size", EntityUi.Dash(PlanSliceText.Estimate(Context.Loc, slice)));
            string limit = PlanSliceText.Limit(Context.Loc, slice);
            Detail.Row("Limit", limit.Length > 0 ? limit : T("Not set"));
            if (slice.CandidateCaptainCount > 0)
            {
                string names = String.Join(", ", slice.CandidateCaptainIds.Select(id => CaptainName(id) ?? id));
                int more = slice.CandidateCaptainCount - slice.CandidateCaptainIds.Count;
                Detail.Row("Who can run it", more > 0 ? names + ", " + T("and {{count}} more", LocalizationArgs.Of("count", Context.Loc.FormatNumber(more))) : names);
            }

            if (!String.IsNullOrEmpty(slice.Verifier)) Detail.Row("Checked by", _Employees.TryGetValue(slice.Verifier, out string? verifier) ? verifier : slice.Verifier);
        }

        private void ShowPlan(PlanFitReport report)
        {
            Plan.Reset();
            if (Mission?.FanOutCompletedUtc.HasValue == true) Plan.Row("", T("This plan is dispatched. Its slices are missions now; change those instead."), t => t.Warning);
            else if (IsClosed()) Plan.Row("", T("This plan was stopped and will not be dispatched."), t => t.Warning);
            foreach (string error in report.ContractErrors) Plan.Row("Problem", error, t => t.Error);
            foreach (PlanSliceFinding finding in PlanSliceText.OtherFindings(report)) Plan.Row(T("Slice {{number}}", LocalizationArgs.Of("number", finding.Slice)), finding.Message, t => t.Error);
            Plan.Link("Mission", Mission?.Title ?? EntityId, () => Context.Navigate("/missions/" + Uri.EscapeDataString(EntityId)));
            if (!String.IsNullOrEmpty(Mission?.VoyageId)) Plan.Link("Voyage", Mission.VoyageId, () => Context.Navigate("/voyages/" + Uri.EscapeDataString(Mission.VoyageId)));
            if (!String.IsNullOrEmpty(Mission?.EmployeeName)) Plan.Row("Planned by", Mission.EmployeeName);
            Plan.Row("Slices", Context.Loc.FormatNumber(report.Slices.Count));
            if (Mission != null) Plan.Row("Created", EntityUi.Date(Context, Mission.CreatedUtc));
            Plan.Row("ID", EntityId, t => t.Code);
        }

        private string T(string text, IDictionary<string, object?> args)
        {
            return Context.Loc.T(text, args);
        }

        #endregion
    }
}
