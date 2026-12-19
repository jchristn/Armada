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
    /// Missions, Feedback, Disputes: findings their addressee rejected and their author stands by. A row opens the finding, which holds both positions. UI-thread only.
    /// </summary>
    public class DisputesScreen : FeedbackListScreen<Dispute>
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
        public DisputesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Disputes", "Findings two employees do not agree on, and who decides.", "disputes", r => r.Id, ArmadaEventTypes.DisputeChanged)
        {
            Fill(StateFilter, "State", Enum.GetValues<DisputeStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.State(s)))), String.IsNullOrEmpty(LineageFilter.Value) ? nameof(DisputeStateEnum.Open) : "");
            Fill(LevelFilter, "Waits for", Enum.GetValues<EscalationLevelEnum>().Select(l => new SelectOption<string>(l.ToString(), context.Loc.T(FeedbackText.Level(l)))));
            Filters.Add("State", StateFilter, 20);
            Filters.Add("Waits for", LevelFilter, 15);
            Grid.AddColumn(new GridColumn<Dispute>("subject", "Dispute", r => FeedbackText.DisputeSign + " " + r.Subject) { Weight = 4, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<Dispute>("state", "State", r => Context.Loc.T(FeedbackText.State(r.State))) { Width = 21, Style = (r, t) => r.State == DisputeStateEnum.Open ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<Dispute>("holder", "Waits for", r => r.State == DisputeStateEnum.Open ? FeedbackText.Holder(Context, r.HolderEmployeeId) : "-") { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Dispute>("decision", "Decision", r => Context.Loc.T(FeedbackText.Decision(r.Decision))) { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Dispute>("createdUtc", "Created", r => ScreenOps.Relative(Context, r.CreatedUtc)) { Width = 9, Style = (r, t) => t.Muted });
            Grid.Loader = LoadAsync;
            Start("No dispute here. One starts when an employee rejects a finding and the reviewer stands by it.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string PathOf(Dispute row)
        {
            return FeedbackLinks.Finding(row.Id);
        }

        /// <inheritdoc />
        protected override string? LineageOf(Dispute row)
        {
            return row.LineageId;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Dispute row)
        {
            return Context.Loc.T("Dispute") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<Dispute>> LoadAsync(GridQuery query, CancellationToken token)
        {
            DisputeEnumerateRequest request = new DisputeEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                Level = String.IsNullOrEmpty(LevelFilter.Value) ? null : Enum.Parse<EscalationLevelEnum>(LevelFilter.Value),
                EmployeeId = Employee(),
                LineageId = Lineage()
            };
            request.CopyPagingFrom(query.Paging);
            return PageOf(await Context.Client.Disputes.EnumerateAsync(request, token).ConfigureAwait(false));
        }

        #endregion
    }
}
