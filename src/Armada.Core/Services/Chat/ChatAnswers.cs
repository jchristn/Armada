namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using SyslogLogging;

    /// <summary>
    /// Takes the answer of an executive back to the thread it was asked in (AG-16.5). A turn is answered in a chat when it read
    /// a message from there, or when it read no message of a person and reports on work that a conversation from a chat started, or
    /// runs a one-time wake that the executive asked for in such a conversation.
    /// What somebody writes in Armada itself is answered only there. A turn has one key, so it is answered once, however often
    /// its end is seen.
    /// </summary>
    public sealed class ChatAnswers
    {
        /// <summary>
        /// The line below an answer that left something for a person to decide.
        /// </summary>
        public const string DecisionWaits = "_A decision waits for you in Armada, under Needs You._";

        /// <summary>
        /// The line below questions the employee asks: a reply in the thread answers them.
        /// </summary>
        public const string QuestionWaits = "_Reply here with the number of an option, or in your own words._";

        private const string _Header = "[ChatAnswers] ";
        private const int _Recent = 500;
        private readonly DatabaseDriver _Database;
        private readonly ChatOutbox _Outbox;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="outbox">Posts.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatAnswers(DatabaseDriver database, ChatOutbox outbox, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Post the answer of a turn that ended, if it belongs in a chat.
        /// </summary>
        /// <param name="turn">The turn.</param>
        /// <param name="finished">Whether it finished with an answer.</param>
        /// <param name="answer">The answer, or why there is none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many threads it was posted in.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the turn is null.</exception>
        public async Task<int> OnTurnEndedAsync(Turn turn, bool finished, string? answer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            if (String.IsNullOrEmpty(turn.ConversationId) || turn.Kind == TurnKindEnum.Summary || turn.Kind == TurnKindEnum.Narration) return 0;
            List<ChatThread> threads = await _Database.ChatThreads.EnumerateByConversationAsync(turn.ConversationId, token).ConfigureAwait(false);
            if (threads.Count == 0) return 0;

            List<string> read = (await _Database.EmployeeInbox.EnumerateByTurnAsync(turn.Id, token).ConfigureAwait(false)).Where(i => i.MessageId != null).Select(i => i.MessageId!).ToList();
            List<ChatEvent> asked = await _Database.ChatEvents.EnumerateByMessagesAsync(read, token).ConfigureAwait(false);
            if (asked.Count > 0) threads = threads.Where(t => asked.Any(e => e.ConnectionId == t.ConnectionId && e.ChannelId == t.ChannelId)).ToList();
            else if (read.Count > 0 || !await IsReportAsync(turn, token).ConfigureAwait(false)) return 0;

            // Whoever answered it before this ran has no more use for it here. A reply in the thread is an ordinary message, which counts as the answer.
            ConversationQuestionSet? questions = (await _Database.ConversationQuestions.EnumerateByTurnAsync(turn.TenantId, turn.Id, token).ConfigureAwait(false)).Find(s => s.State == ConversationQuestionStateEnum.Open);
            string text = finished && !String.IsNullOrWhiteSpace(answer) ? answer.Trim() : asked.Count == 0 || finished && questions != null ? String.Empty
                : turn.State == TurnStateEnum.Cancelled ? "The answer was stopped before it was finished. Write again to go on." : "I could not answer this. The reason is in Armada. Write again to try once more.";
            if (text.Length == 0 && questions == null) return 0;
            List<Proposal> waiting = await _Database.Proposals.EnumerateByConversationAsync(turn.TenantId, turn.ConversationId, ProposalStatusEnum.Pending, token).ConfigureAwait(false);
            Employee? employee = turn.EmployeeId == null ? null : await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false);
            int posted = 0;
            foreach (ChatThread thread in threads)
            {
                ChatLink? link = await _Database.ChatLinks.ReadAsync(thread.TenantId, thread.LinkId, token).ConfigureAwait(false);
                if (link == null || !link.Enabled) continue;
                List<ChatPost> posts = text.Length == 0 ? new List<ChatPost>() : await _Outbox.QueueAsync(new ChatPost
                {
                    TenantId = thread.TenantId, ConnectionId = thread.ConnectionId, LinkId = link.Id, ChannelId = thread.ChannelId, ThreadId = thread.ReplyThreadId(),
                    SourceKey = "turn:" + turn.Id + ":" + thread.Id, Text = text, EmployeeId = turn.EmployeeId, AuthorName = employee?.Name, LineageId = turn.LineageId, ConversationId = turn.ConversationId
                }, link.Show, token).ConfigureAwait(false);
                // Whole also where a channel shows summaries, because options that are cut cannot be chosen.
                if (questions != null)
                {
                    posts.AddRange(await _Outbox.QueueAsync(new ChatPost
                    {
                        TenantId = thread.TenantId, ConnectionId = thread.ConnectionId, LinkId = link.Id, ChannelId = thread.ChannelId, ThreadId = thread.ReplyThreadId(),
                        SourceKey = "question:" + questions.Id + ":" + thread.Id, Text = ConversationQuestionText.Ask(questions.Questions) + "\n\n" + QuestionWaits, EmployeeId = turn.EmployeeId, AuthorName = employee?.Name, LineageId = turn.LineageId, ConversationId = turn.ConversationId
                    }, ChatShowEnum.Full, token).ConfigureAwait(false));
                }

                if (posts.Count == 0) continue;
                posted++;
                // Its own post, so that a long answer that is cut does not lose it.
                if (waiting.Any(p => p.TurnId == turn.Id))
                {
                    await _Outbox.QueueAsync(new ChatPost
                    {
                        TenantId = thread.TenantId, ConnectionId = thread.ConnectionId, LinkId = link.Id, ChannelId = thread.ChannelId, ThreadId = thread.ReplyThreadId(),
                        SourceKey = "decision:" + turn.Id + ":" + thread.Id, Text = DecisionWaits, LineageId = turn.LineageId, ConversationId = turn.ConversationId
                    }, ChatShowEnum.Full, token).ConfigureAwait(false);
                }
            }

            return posted;
        }

        /// <summary>
        /// Post the answers whose turn ended while nobody saw it: the Admiral stopped in between, or the turn was faster than the
        /// record of its message.
        /// </summary>
        /// <param name="sinceUtc">How far to look back.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many threads got an answer.</returns>
        public async Task<int> CatchUpAsync(DateTime sinceUtc, CancellationToken token = default)
        {
            int posted = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ChatEvent said in await _Database.ChatEvents.EnumerateSaidSinceAsync(sinceUtc, _Recent, token).ConfigureAwait(false))
            {
                try
                {
                    posted += await AnswerAsync(said, seen, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "the answer to chat event " + said.Id + " was not posted: " + ex.Message);
                }
            }

            return posted;
        }

        /// <summary>
        /// Post the answer to a message if the turn that read it has ended.
        /// </summary>
        /// <param name="said">The message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many threads got an answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the message is null.</exception>
        public Task<int> AnswerAsync(ChatEvent said, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(said);
            return AnswerAsync(said, new HashSet<string>(StringComparer.Ordinal), token);
        }

        private async Task<int> AnswerAsync(ChatEvent said, HashSet<string> seen, CancellationToken token)
        {
            if (said.ConversationId == null || said.ConversationMessageId == null) return 0;
            EmployeeInboxItem? item = await _Database.EmployeeInbox.ReadByMessageAsync(said.ConversationId, said.ConversationMessageId, token).ConfigureAwait(false);
            // What waits, or waits again after a restart, is answered by a later turn.
            if (item?.TurnId == null || item.State != InboxItemStateEnum.Done || !seen.Add(item.TurnId)) return 0;
            Turn? turn = await _Database.Turns.ReadAsync(item.TurnId, token).ConfigureAwait(false);
            if (turn?.EndedUtc == null) return 0;
            ConversationMessage? reply = String.IsNullOrEmpty(turn.ReplyMessageId) ? null : await _Database.ConversationMessages.ReadAsync(turn.TenantId, turn.ReplyMessageId, token).ConfigureAwait(false);
            bool finished = turn.State == TurnStateEnum.Finished;
            return await OnTurnEndedAsync(turn, finished, finished ? reply?.ContentText : null, token).ConfigureAwait(false);
        }

        // A follow-up (after a decision, or a one-time wake that was asked for in this conversation), or the report of finished
        // work. The wakes of standing orders, triggers and listening run in the employee's own thread, which has no chat thread.
        private async Task<bool> IsReportAsync(Turn turn, CancellationToken token)
        {
            if (turn.Kind == TurnKindEnum.FollowUp || turn.Kind == TurnKindEnum.Report) return true;
            ConversationMessage? reply = String.IsNullOrEmpty(turn.ReplyMessageId) ? null : await _Database.ConversationMessages.ReadAsync(turn.TenantId, turn.ReplyMessageId, token).ConfigureAwait(false);
            return reply?.Kind == ConversationMessageKindEnum.WorkReport;
        }
    }
}
