namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;

    /// <summary>
    /// Asks the built-in executive one question and follows the conversation until the answer or an error is stored
    /// (dashboard <c>lib/useFirstAnswer.ts</c>). Only a stored error counts as a failure: a slow or queued turn keeps
    /// waiting, and a failed poll is tried again. Lives on the UI loop.
    /// </summary>
    public sealed class SetupFirstAnswer : IDisposable
    {
        /// <summary>
        /// Milliseconds between polls.
        /// </summary>
        public static int PollMs { get; set; } = 2000;

        /// <summary>
        /// After this long the wizard says that nobody has to wait for the answer.
        /// </summary>
        public static TimeSpan SlowAfter { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>
        /// Where the question stands.
        /// </summary>
        public SetupFirstAnswerStateEnum State { get; private set; } = SetupFirstAnswerStateEnum.Idle;

        /// <summary>
        /// Name of the built-in executive.
        /// </summary>
        public string Executive { get; private set; } = "Ask Armada";

        /// <summary>
        /// The conversation, or empty until it exists. It outlives a failure, so that a second try stays in the same one.
        /// </summary>
        public string ConversationId { get; private set; } = "";

        /// <summary>
        /// The answer, or what has arrived of it.
        /// </summary>
        public string Text { get; private set; } = "";

        /// <summary>
        /// Why there is no answer.
        /// </summary>
        public string Error { get; private set; } = "";

        /// <summary>
        /// The answer takes longer than usual.
        /// </summary>
        public bool Slow { get; private set; } = false;

        /// <summary>
        /// The agent waits for a permission that only the conversation's page can give.
        /// </summary>
        public bool NeedsPermission { get; private set; } = false;

        /// <summary>
        /// Why the turn has not started, in the server's words, or empty.
        /// </summary>
        public string WaitDetail { get; private set; } = "";

        private readonly TuiContext _Context;
        private readonly Action _Changed;
        private string _Key = "";
        private int _Generation = 0;
        private DateTime _AskedUtc = DateTime.UtcNow;

        /// <summary>
        /// Instantiate, and read the name of the built-in executive.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="changed">Called on the UI loop after each change.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public SetupFirstAnswer(TuiContext context, Action changed)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Changed = changed ?? throw new ArgumentNullException(nameof(changed));
            _ = ScreenOps.Quiet(_Context, () => _Context.Client.Employees.EnumerateAsync(new EmployeeEnumerateRequest { IsBuiltIn = true, HasOffice = true, MaxResults = 1 }), page =>
            {
                string? name = page?.Objects?.FirstOrDefault()?.Name;
                if (String.IsNullOrEmpty(name)) return;
                Executive = name;
                _Changed();
            });
        }

        /// <summary>
        /// Whether a captain can be the one a person talks to: Armada can make its agent ask before it acts.
        /// </summary>
        /// <param name="captain">The captain.</param>
        /// <returns>True when it can.</returns>
        /// <exception cref="ArgumentNullException">The captain is missing.</exception>
        public static bool CanHost(Captain captain)
        {
            ArgumentNullException.ThrowIfNull(captain);
            return CaptainThreadMcpPlanner.SupportsApprovalGating(captain.Runtime);
        }

        /// <summary>
        /// The suggested question. It names the repository's address, without any password in it, so that the agent finds it.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="vessel">The vessel.</param>
        /// <returns>The question, in the person's language.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public static string Question(TuiContext context, Vessel vessel)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(vessel);
            string address = Regex.Replace(vessel.RepoUrl ?? "", "//[^/@]*@", "//");
            return context.Loc.T("Look at the vessel {{vessel}}. What is it, and what would you improve first? Answer in a few short sentences and do not change anything.",
                LocalizationArgs.Of("vessel", address.Length > 0 ? vessel.Name + " (" + address + ")" : vessel.Name));
        }

        /// <summary>
        /// Ask. A second question about the same vessel and captain goes to the same conversation.
        /// </summary>
        /// <param name="vesselId">The vessel, or null for an organization that has no repository yet.</param>
        /// <param name="captainId">The captain that answers.</param>
        /// <param name="question">The question.</param>
        public void Ask(string? vesselId, string captainId, string question)
        {
            int generation = ++_Generation;
            string key = (vesselId ?? "") + " " + captainId;
            if (key != _Key)
            {
                _Key = key;
                ConversationId = "";
            }

            State = SetupFirstAnswerStateEnum.Asking;
            Text = "";
            Error = "";
            Slow = false;
            NeedsPermission = false;
            WaitDetail = "";
            _AskedUtc = DateTime.UtcNow;
            string conversationId = ConversationId;
            _ = Task.Run(async () =>
            {
                try
                {
                    if (conversationId.Length == 0)
                    {
                        Conversation? conversation = await _Context.Client.Conversations.CreateAsync(new ConversationCreateRequest { VesselId = vesselId, CaptainId = captainId }).ConfigureAwait(false);
                        conversationId = conversation?.Id ?? "";
                    }

                    ConversationSendMessageResult? sent = await _Context.Client.Conversations.SendMessageAsync(conversationId, question).ConfigureAwait(false);
                    Post(generation, () =>
                    {
                        ConversationId = conversationId;
                        State = SetupFirstAnswerStateEnum.Waiting;
                        _ = PollAsync(generation, conversationId, sent?.MessageId ?? "");
                    });
                }
                catch (Exception ex)
                {
                    Post(generation, () =>
                    {
                        ConversationId = conversationId;
                        State = SetupFirstAnswerStateEnum.Failed;
                        Error = ex.Message;
                    });
                }
            });
            _Changed();
        }

        /// <summary>
        /// Forget the question and its answer, for another vessel.
        /// </summary>
        public void Reset()
        {
            _Generation++;
            _Key = "";
            ConversationId = "";
            State = SetupFirstAnswerStateEnum.Idle;
            Text = "";
            Error = "";
        }

        /// <summary>
        /// Stop following. The turn goes on, and its answer is kept in the conversation.
        /// </summary>
        public void Dispose()
        {
            _Generation++;
        }

        private static ConversationMessage? Reply(List<ConversationMessage> messages, string messageId)
        {
            ConversationMessage? question = messages.FirstOrDefault(m => m.Id == messageId);
            if (question == null) return null;
            return messages.Where(m => m.Sequence > question.Sequence).OrderBy(m => m.Sequence).FirstOrDefault(m =>
                m.Kind == ConversationMessageKindEnum.Error
                || (m.Role == ConversationMessageRoleEnum.Assistant && m.Kind == ConversationMessageKindEnum.Text && !String.IsNullOrWhiteSpace(m.ContentText)));
        }

        private async Task PollAsync(int generation, string conversationId, string messageId)
        {
            while (Volatile.Read(ref _Generation) == generation)
            {
                await Task.Delay(PollMs).ConfigureAwait(false);
                ConversationMessage? reply = null;
                ConversationDetail? detail = null;
                try
                {
                    ConversationMessagePage? page = await _Context.Client.Conversations.EnumerateMessagesAsync(conversationId, new ConversationMessageEnumerateQuery { MaxResults = 20 }).ConfigureAwait(false);
                    reply = Reply(page?.Messages ?? new List<ConversationMessage>(), messageId);
                    if (reply == null) detail = await _Context.Client.Conversations.GetAsync(conversationId).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // The next poll tries again. Somebody whose server is gone sees that the wait is long and can leave.
                }

                Post(generation, () =>
                {
                    if (reply != null)
                    {
                        bool failed = reply.Kind == ConversationMessageKindEnum.Error;
                        State = failed ? SetupFirstAnswerStateEnum.Failed : SetupFirstAnswerStateEnum.Answered;
                        Text = failed ? "" : (reply.ContentText ?? "").Trim();
                        Error = failed ? (reply.ContentText ?? "").Trim() : "";
                        NeedsPermission = false;
                        return;
                    }

                    Slow = DateTime.UtcNow - _AskedUtc >= SlowAfter;
                    if (detail == null) return;
                    NeedsPermission = detail.PendingCliPermissionCount > 0;
                    WaitDetail = detail.ActiveTurn?.WaitDetail ?? "";
                    if (!String.IsNullOrEmpty(detail.ActiveTurn?.Text)) Text = detail.ActiveTurn.Text;
                });
                if (reply != null) return;
            }
        }

        private void Post(int generation, Action change)
        {
            _Context.Dispatcher.Post(() =>
            {
                if (generation != _Generation) return;
                change();
                _Changed();
            });
        }
    }
}
