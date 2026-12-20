namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The two ways a person reaches an employee: Talk opens a conversation, and Leave A Message sends something that waits
    /// for no answer. Also a reply in a thread. UI-thread only.
    /// </summary>
    public class MessageDialogs
    {
        #region Public-Members

        /// <summary>
        /// The most characters a message takes.
        /// </summary>
        public const int MaxLength = 16000;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public MessageDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open a conversation with an employee: an executive's office, or a new conversation with anybody else.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="name">Its name.</param>
        /// <param name="hasOffice">True for an employee with an office.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public void Talk(string employeeId, string name, bool hasOffice)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            if (hasOffice)
            {
                _Context.Navigate("/executives/" + Uri.EscapeDataString(employeeId));
                return;
            }

            ConversationCreateRequest request = new ConversationCreateRequest { EmployeeId = employeeId, Title = _Context.Loc.T("Talk with {{name}}", LocalizationArgs.Of("name", name)) };
            ScreenOps.Run(_Context, () => _Context.Client.Conversations.CreateAsync(request), created =>
            {
                if (created != null) _Context.Navigate("/conversations/" + Uri.EscapeDataString(created.Id));
            }, "The conversation could not be opened.");
        }

        /// <summary>
        /// Leave a message for an employee.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="name">Its name.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public FormModal Leave(string employeeId, string name)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            FormView form = new FormView();
            InputField subject = form.AddField("Subject", new InputField());
            MultilineField body = form.AddField("Message", new MultilineField(), null, 5);
            ToggleField urgent = form.AddField("Urgent", new ToggleField(false, "Read it before other work"));
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Leave a message", form, _Context, "Send")
            {
                Intro = _Context.Loc.T("{{name}} reads it before its next work and does not have to answer. Use Talk when you want an answer.", LocalizationArgs.Of("name", name))
            };
            MessageSendRequest request = new MessageSendRequest();
            Func<string?> check = () =>
            {
                if (String.IsNullOrWhiteSpace(subject.Value)) return "Enter a subject.";
                request = new MessageSendRequest { To = new List<string> { employeeId }, Subject = subject.Value.Trim(), Body = body.Value.Trim(), Urgency = urgent.Value ? InboxUrgencyEnum.Urgent : InboxUrgencyEnum.Normal };
                return Problem(body.Value);
            };
            return Send(modal, check, () => request, sent =>
            {
                string thread = sent.MessageThreadId;
                _Context.Notifications.Toast(NotificationSeverityEnum.Success, _Context.Loc.T("The message is sent."), "Open|verb", () => _Context.Navigate(FeedbackLinks.Thread(thread)), FeedbackLinks.Thread(thread));
            });
        }

        /// <summary>
        /// Write another message in a thread.
        /// </summary>
        /// <param name="thread">Thread that is not closed.</param>
        /// <param name="done">Called after it was sent, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="thread"/> is null.</exception>
        public FormModal Reply(MessageThread thread, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(thread);
            FormView form = new FormView();
            MultilineField body = form.AddField("Message", new MultilineField(), null, 5);
            ToggleField urgent = form.AddField("Urgent", new ToggleField(false, "Read it before other work"));
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Write a message", form, _Context, "Send")
            {
                Intro = thread.Subject + (thread.State == MessageThreadStateEnum.Frozen ? "\n" + _Context.Loc.T("This thread is frozen. Your message opens it again.") : "")
            };
            return Send(modal, () => Problem(body.Value), () => new MessageSendRequest { MessageThreadId = thread.Id, Body = body.Value.Trim(), Urgency = urgent.Value ? InboxUrgencyEnum.Urgent : InboxUrgencyEnum.Normal }, _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The message is sent.");
                done?.Invoke();
            });
        }

        #endregion

        #region Private-Methods

        private string? Problem(string body)
        {
            if (String.IsNullOrWhiteSpace(body)) return "Write a message.";
            return body.Trim().Length > MaxLength ? _Context.Loc.T("A message takes at most {{count}} characters.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(MaxLength))) : null;
        }

        private FormModal Send(FormModal modal, Func<string?> check, Func<MessageSendRequest> request, Action<AgentMessage> sent)
        {
            AgentMessage? message = null;
            modal.SubmitAsync = async () =>
            {
                string? problem = check();
                if (problem != null) return problem;
                message = await _Context.Client.Messages.SendAsync(request()).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) sent(message ?? new AgentMessage());
            });
            return modal;
        }

        #endregion
    }
}
