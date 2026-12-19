namespace Armada.Tui.Screens.Feedback
{
    using System;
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
    /// Missions, Feedback, Consults: one employee asked another and waits for the answer, or got it. UI-thread only.
    /// </summary>
    public class ConsultsScreen : FeedbackListScreen<Consult>
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConsultsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Consults", "Questions employees asked each other, with the answers.", "consults", r => r.Id, ArmadaEventTypes.ConsultChanged)
        {
            Fill(StateFilter, "State", Enum.GetValues<ConsultStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.State(s)))));
            Filters.Add("State", StateFilter, 17);
            Grid.AddColumn(new GridColumn<Consult>("question", "Question", r => r.QuestionText) { Weight = 4, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<Consult>("state", "State", r => StatusBadge.Marker(FeedbackText.Severity(r.State)) + " " + Context.Loc.T(FeedbackText.State(r.State))) { Width = 17, Style = (r, t) => StatusBadge.Style(FeedbackText.Severity(r.State), t) });
            Grid.AddColumn(new GridColumn<Consult>("asker", "Asked by", r => FeedbackText.Who(Context, r.AskerName, r.AskerEmployeeId, null)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Consult>("answerer", "Asked", r => FeedbackText.Who(Context, r.EmployeeName, r.EmployeeId, null)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Consult>("createdUtc", "Created", r => ScreenOps.Relative(Context, r.CreatedUtc)) { Width = 9, Style = (r, t) => t.Muted });
            Grid.Loader = LoadAsync;
            Start("No employee asked another one yet.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string PathOf(Consult row)
        {
            return FeedbackLinks.Consult(row.Id);
        }

        /// <inheritdoc />
        protected override string? LineageOf(Consult row)
        {
            return row.LineageId;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Consult row)
        {
            return Context.Loc.T("Consult") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<Consult>> LoadAsync(GridQuery query, CancellationToken token)
        {
            ConsultEnumerateRequest request = new ConsultEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                EmployeeId = Employee(),
                LineageId = Lineage()
            };
            request.CopyPagingFrom(query.Paging);
            return PageOf(await Context.Client.Consults.EnumerateAsync(request, token).ConfigureAwait(false));
        }

        #endregion
    }
}
