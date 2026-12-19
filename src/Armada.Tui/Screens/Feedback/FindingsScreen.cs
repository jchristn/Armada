namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Missions, Feedback, Findings: what reviewers found, for whom, and what became of it. The ones that are not settled are
    /// shown first; a lineage's list shows all of them. UI-thread only.
    /// </summary>
    public class FindingsScreen : FeedbackListScreen<Finding>
    {
        #region Public-Members

        /// <summary>
        /// Value of <see cref="FeedbackListScreen{T}.StateFilter"/> for every finding that is not settled.
        /// </summary>
        public const string NotSettled = "unsettled";

        /// <summary>
        /// Severity filter.
        /// </summary>
        public SelectField<string> SeverityFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Outcome filter.
        /// </summary>
        public SelectField<string> OutcomeFilter { get; } = new SelectField<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FindingsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Findings", "What reviewers found wrong, and what was done about each.", "findings", f => f.Id, ArmadaEventTypes.FindingChanged)
        {
            List<SelectOption<string>> states = new List<SelectOption<string>> { new SelectOption<string>(NotSettled, context.Loc.T("Not settled")) };
            states.AddRange(Enum.GetValues<FindingStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.State(s)))));
            Fill(StateFilter, "State", states, String.IsNullOrEmpty(LineageFilter.Value) ? NotSettled : "");
            Fill(SeverityFilter, "Severity", new[] { HandoffFindingSeverityEnum.Blocking, HandoffFindingSeverityEnum.NonBlocking }.Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.Weight(s)))));
            Fill(OutcomeFilter, "Outcome", Enum.GetValues<FindingDispositionEnum>().Select(d => new SelectOption<string>(d.ToString(), context.Loc.T(FeedbackText.Disposition(d)))));
            Filters.Add("State", StateFilter, 17);
            Filters.Add("Severity", SeverityFilter, 14);
            Filters.Add("Outcome", OutcomeFilter, 14);
            Grid.AddColumn(new GridColumn<Finding>("finding", "Finding", f => FeedbackText.FindingSign + " " + f.Scenario) { Weight = 4, MinWidth = 20, Primary = true, Style = (f, t) => t.Link });
            Grid.AddColumn(new GridColumn<Finding>("state", "State", f => StatusBadge.Marker(FeedbackText.Severity(f.State)) + " " + Context.Loc.T(FeedbackText.State(f.State))) { Width = 21, Style = (f, t) => StatusBadge.Style(FeedbackText.Severity(f.State), t) });
            Grid.AddColumn(new GridColumn<Finding>("outcome", "Outcome", f => Context.Loc.T(FeedbackText.Disposition(f.Disposition))) { Width = 16 });
            Grid.AddColumn(new GridColumn<Finding>("to", "For", f => FeedbackText.Addressee(Context, f)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Finding>("from", "Found by", f => FeedbackText.Who(Context, f.AuthorEmployeeName, f.AuthorEmployeeId, f.AuthorUserId)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Finding>("severity", "Severity", f => Context.Loc.T(FeedbackText.Weight(f.Severity))) { Width = 15, Style = (f, t) => f.Severity == HandoffFindingSeverityEnum.Blocking ? t.Error : t.Muted });
            Grid.AddColumn(new GridColumn<Finding>("createdUtc", "Created", f => ScreenOps.Relative(Context, f.CreatedUtc)) { Width = 9, Style = (f, t) => t.Muted });
            Grid.Loader = LoadAsync;
            Start("No finding here. A reviewer's findings appear as soon as a review reports them.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string PathOf(Finding row)
        {
            return FeedbackLinks.Finding(row.Id);
        }

        /// <inheritdoc />
        protected override string? LineageOf(Finding row)
        {
            return row.LineageId;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Finding row)
        {
            return Context.Loc.T("Finding") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<Finding>> LoadAsync(GridQuery query, CancellationToken token)
        {
            string? state = StateFilter.Value;
            FindingEnumerateRequest request = new FindingEnumerateRequest
            {
                UnsettledOnly = state == NotSettled,
                Status = String.IsNullOrEmpty(state) || state == NotSettled ? null : state,
                Severity = String.IsNullOrEmpty(SeverityFilter.Value) ? null : Enum.Parse<HandoffFindingSeverityEnum>(SeverityFilter.Value),
                Disposition = String.IsNullOrEmpty(OutcomeFilter.Value) ? null : Enum.Parse<FindingDispositionEnum>(OutcomeFilter.Value),
                EmployeeId = Employee(),
                LineageId = Lineage()
            };
            request.CopyPagingFrom(query.Paging);
            return PageOf(await Context.Client.Findings.EnumerateAsync(request, token).ConfigureAwait(false));
        }

        #endregion
    }
}
