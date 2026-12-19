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
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One thread of messages, oldest first, with a reply. UI-thread only.
    /// </summary>
    public class MessageThreadScreen : EntityDetailScreen<MessageThreadDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Message thread"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private readonly MessageDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public MessageThreadScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new MessageDialogs(context);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.MessageSent }; }
        }

        /// <inheritdoc />
        protected override Task<MessageThreadDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Messages.GetThreadAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Messages", Overview);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("reply", "Write", () => _Dialogs.Reply(Entity!.Thread, Reload), () => Entity != null && Entity.Thread.State != MessageThreadStateEnum.Closed, "w");
            AddAction("lineage", "Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(Entity!.Thread.LineageId!)), () => !String.IsNullOrEmpty(Entity?.Thread.LineageId));
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(MessageThreadDetail entity)
        {
            return entity.Thread.Subject;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(MessageThreadDetail entity)
        {
            return new[] { FeedbackText.State(entity.Thread.State) };
        }

        /// <inheritdoc />
        protected override void Populate(MessageThreadDetail detail)
        {
            MessageThread thread = detail.Thread;
            Overview.Reset();
            if (thread.State == MessageThreadStateEnum.Frozen) Overview.Row("Frozen", T("These employees wrote to each other too often. A message from a person opens the thread again."), t => t.Warning);
            else if (thread.State == MessageThreadStateEnum.Closed) Overview.Row("Closed", T("Nobody can write here any more. Start a new thread instead."), t => t.Muted);
            foreach (AgentMessage message in detail.Messages.OrderBy(m => m.Sequence))
            {
                Overview.Section(FeedbackText.Who(Context, message.SenderName, message.SenderEmployeeId, message.SenderUserId) + "  " + ScreenOps.DateTimeText(Context, message.CreatedUtc));
                Overview.Row("For", String.Join(", ", message.Recipients.Select(r => Recipient(r))), t => t.Muted);
                if (message.Urgency == InboxUrgencyEnum.Urgent) Overview.Row("Urgent", T("Read it before other work"), t => t.Warning);
                LongText.Add(Overview, "", message.BodyText);
            }

            if (detail.Messages.Count == 0) Overview.Row("", T("There is no message here that you can read."), t => t.Muted);
        }

        #endregion

        #region Private-Methods

        private string Recipient(AgentMessageRecipient recipient)
        {
            string name = FeedbackText.Who(Context, recipient.Name, recipient.EmployeeId, recipient.UserId);
            return recipient.DeliveredUtc.HasValue ? name : name + " (" + T("not read yet") + ")";
        }

        #endregion
    }
}
