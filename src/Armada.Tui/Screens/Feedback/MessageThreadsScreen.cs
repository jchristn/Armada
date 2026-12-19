namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Globalization;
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
    /// Missions, Feedback, Messages: threads of messages that wait for no answer. UI-thread only.
    /// </summary>
    public class MessageThreadsScreen : FeedbackListScreen<MessageThread>
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public MessageThreadsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Messages", "What employees and people wrote to each other.", "message-threads", r => r.Id, ArmadaEventTypes.MessageSent)
        {
            Fill(StateFilter, "State", Enum.GetValues<MessageThreadStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(FeedbackText.State(s)))));
            Filters.Add("State", StateFilter, 17);
            Grid.AddColumn(new GridColumn<MessageThread>("subject", "Subject", r => r.Subject) { Weight = 4, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<MessageThread>("state", "State", r => Context.Loc.T(FeedbackText.State(r.State))) { Width = 13, Style = (r, t) => r.State == MessageThreadStateEnum.Frozen ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<MessageThread>("count", "Messages", r => r.MessageCount.ToString(CultureInfo.InvariantCulture)) { Width = 11 });
            Grid.AddColumn(new GridColumn<MessageThread>("by", "Started by", r => FeedbackText.Who(Context, null, r.CreatedByEmployeeId, r.CreatedByUserId)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<MessageThread>("last", "Last message", r => ScreenOps.Relative(Context, r.LastMessageUtc)) { Width = 14, Style = (r, t) => t.Muted });
            Grid.Loader = LoadAsync;
            Start("No message yet. Leave one for an employee from its page.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string PathOf(MessageThread row)
        {
            return FeedbackLinks.Thread(row.Id);
        }

        /// <inheritdoc />
        protected override string? LineageOf(MessageThread row)
        {
            return row.LineageId;
        }

        /// <inheritdoc />
        protected override string JsonTitle(MessageThread row)
        {
            return Context.Loc.T("Message thread") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<MessageThread>> LoadAsync(GridQuery query, CancellationToken token)
        {
            MessageThreadEnumerateRequest request = new MessageThreadEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                EmployeeId = Employee(),
                LineageId = Lineage()
            };
            request.CopyPagingFrom(query.Paging);
            return PageOf(await Context.Client.Messages.EnumerateThreadsAsync(request, token).ConfigureAwait(false));
        }

        #endregion
    }
}
