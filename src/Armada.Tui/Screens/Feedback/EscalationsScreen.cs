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
    /// Missions, Feedback, Escalations: questions an employee could not answer itself, with the level they wait at. UI-thread only.
    /// </summary>
    public class EscalationsScreen : FeedbackListScreen<Escalation>
    {
        #region Public-Members

        /// <summary>
        /// Who it waits for.
        /// </summary>
        public SelectField<string> LevelFilter { get; } = new SelectField<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EscalationsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Escalations", "Questions employees passed up, and who has to answer.", "escalations", r => r.Id, ArmadaEventTypes.EscalationChanged)
        {
            Fill(StateFilter, "State", Enum.GetValues<EscalationStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.State(s)))), String.IsNullOrEmpty(LineageFilter.Value) ? nameof(EscalationStateEnum.Open) : "");
            Fill(LevelFilter, "Waits for", Enum.GetValues<EscalationLevelEnum>().Select(l => new SelectOption<string>(l.ToString(), context.Loc.T(FeedbackText.Level(l)))));
            Filters.Add("State", StateFilter, 17);
            Filters.Add("Waits for", LevelFilter, 14);
            Grid.AddColumn(new GridColumn<Escalation>("question", "Question", r => FeedbackText.EscalationSign + " " + r.Question) { Weight = 4, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<Escalation>("state", "State", r => Context.Loc.T(FeedbackText.State(r.State))) { Width = 20, Style = (r, t) => r.State == EscalationStateEnum.Open ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<Escalation>("holder", "Waits for", r => r.State == EscalationStateEnum.Open ? FeedbackText.Holder(Context, r.HolderEmployeeId) : "-") { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Escalation>("asker", "Asked by", r => FeedbackText.Who(Context, null, r.EmployeeId, r.UserId)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Escalation>("severity", "Severity", r => Context.Loc.T(r.Severity.ToString())) { Width = 10, Style = (r, t) => r.Severity == EscalationSeverityEnum.Critical ? t.Error : r.Severity == EscalationSeverityEnum.High ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<Escalation>("createdUtc", "Created", r => ScreenOps.Relative(Context, r.CreatedUtc)) { Width = 9, Style = (r, t) => t.Muted });
            Grid.Loader = LoadAsync;
            Start("No question here. An employee asks its manager first, and a person only when nobody below can answer.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string PathOf(Escalation row)
        {
            return FeedbackLinks.Escalation(row.Id);
        }

        /// <inheritdoc />
        protected override string? LineageOf(Escalation row)
        {
            return row.LineageId;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Escalation row)
        {
            return Context.Loc.T("Escalation") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<Escalation>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EscalationEnumerateRequest request = new EscalationEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                Level = String.IsNullOrEmpty(LevelFilter.Value) ? null : Enum.Parse<EscalationLevelEnum>(LevelFilter.Value),
                EmployeeId = Employee(),
                LineageId = Lineage()
            };
            request.CopyPagingFrom(query.Paging);
            return PageOf(await Context.Client.Escalations.EnumerateAsync(request, token).ConfigureAwait(false));
        }

        #endregion
    }
}
