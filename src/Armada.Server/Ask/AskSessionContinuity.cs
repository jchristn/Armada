namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Session continuity for conversation turns (AG-5.13): decides whether a turn continues the harness session of the last
    /// completed turn, keeps the session row and records on the turn what it measured. A session is continued only when the
    /// setting is on, the captain's harness can resume one (Claude Code; the others need the harness's own session id captured
    /// first), the conversation runs on the Admiral's host, the same captain ran the last turn, and every message since then is
    /// in the history window. Anything else runs fresh and starts a new session. The wakes of a standing order continue a session
    /// of their own, apart from the one of the thread they run in.
    /// </summary>
    public sealed class AskSessionContinuity
    {
        #region Private-Members

        private const string _Header = "[AskSessionContinuity] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AskSessionContinuity(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether Armada can continue a session of a runtime: it chooses the session id at the first turn and names it at the
        /// next. Claude Code only (AG-0.17); Codex, Mux, OpenCode and Antigravity resume too, but only by the id their harness
        /// chose, which Armada does not capture yet.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True when it can.</returns>
        public static bool Supports(AgentRuntimeEnum runtime)
        {
            return runtime == AgentRuntimeEnum.ClaudeCode;
        }

        /// <summary>
        /// The messages a session has not seen, or null when some of them fell out of the history window, so the turn must run
        /// fresh.
        /// </summary>
        /// <param name="session">The session.</param>
        /// <param name="history">The history window, oldest first.</param>
        /// <returns>The messages, oldest first, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<ConversationMessage>? Unseen(RunSession session, List<ConversationMessage> history)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(history);
            if (!session.LastSequence.HasValue) return null;
            long seen = session.LastSequence.Value;
            if (history.Count > 0 && history[0].Sequence > seen + 1) return null;
            List<ConversationMessage> unseen = history.Where(m => m.Sequence > seen).OrderBy(m => m.Sequence).ToList();
            return unseen.Count == 0 ? null : unseen;
        }

        /// <summary>
        /// The session a turn can continue, or null to run it fresh. A session that belongs to another captain or runtime is
        /// forgotten.
        /// </summary>
        /// <param name="enabled">Executives.ResumeSessions.</param>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">The captain that answers.</param>
        /// <param name="standingOrderId">The standing order whose wake the turn runs, which keeps a session of its own, or null for the conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or captain is null.</exception>
        public async Task<RunSession?> ResumableAsync(bool enabled, Conversation conversation, Captain captain, string? standingOrderId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(captain);
            if (!enabled || !Supports(captain.Runtime) || !String.IsNullOrEmpty(conversation.HarborId) || !String.IsNullOrEmpty(captain.LaunchHarborId)) return null;
            RunSession? session = await _Database.RunSessions.ReadAsync(Kind(standingOrderId), standingOrderId ?? conversation.Id, token).ConfigureAwait(false);
            if (session == null) return null;
            if (session.CaptainId == captain.Id && session.Runtime == captain.Runtime) return session;
            await ForgetAsync(conversation.Id, standingOrderId, token).ConfigureAwait(false);
            return null;
        }

        /// <summary>
        /// Whether a fresh turn should start a session Armada can continue.
        /// </summary>
        /// <param name="enabled">Executives.ResumeSessions.</param>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">The captain that answers.</param>
        /// <returns>True when it should.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or captain is null.</exception>
        public static bool Starts(bool enabled, Conversation conversation, Captain captain)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(captain);
            return enabled && Supports(captain.Runtime) && String.IsNullOrEmpty(conversation.HarborId) && String.IsNullOrEmpty(captain.LaunchHarborId);
        }

        /// <summary>
        /// What a turn cost. Claude Code reports the cost of the whole session so far, so a turn that continues one is charged what
        /// came on top of the last report. Null when the harness reported nothing, or when the last report is not known.
        /// </summary>
        /// <param name="continued">The session the turn continued, or null for a fresh turn.</param>
        /// <param name="reportedUsd">What the harness reported at the end of the turn.</param>
        /// <returns>The cost of the turn in US dollars, or null.</returns>
        public static double? TurnCost(RunSession? continued, double? reportedUsd)
        {
            if (continued == null || !reportedUsd.HasValue) return reportedUsd;
            if (!continued.ReportedCostUsd.HasValue) return null;
            // A lower total means that the harness began to count again.
            return reportedUsd.Value < continued.ReportedCostUsd.Value ? reportedUsd : reportedUsd.Value - continued.ReportedCostUsd.Value;
        }

        /// <summary>
        /// Keep the session a completed turn ran in, up to the message it last saw.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">The captain that answered.</param>
        /// <param name="sessionId">The session id.</param>
        /// <param name="lastSequence">Sequence of the reply.</param>
        /// <param name="reportedCostUsd">What the harness reported as the cost of the session so far, or null.</param>
        /// <param name="standingOrderId">The standing order whose wake the turn runs, which keeps a session of its own, or null for the conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task SaveAsync(Conversation conversation, Captain captain, string sessionId, long lastSequence, double? reportedCostUsd, string? standingOrderId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(captain);
            if (String.IsNullOrEmpty(sessionId)) throw new ArgumentNullException(nameof(sessionId));
            RunSession? current = await _Database.RunSessions.ReadAsync(Kind(standingOrderId), standingOrderId ?? conversation.Id, token).ConfigureAwait(false);
            bool same = current != null && current.SessionId == sessionId;
            DateTime now = DateTime.UtcNow;
            await _Database.RunSessions.UpsertAsync(new RunSession
            {
                OwnerKind = Kind(standingOrderId),
                OwnerId = standingOrderId ?? conversation.Id,
                TenantId = conversation.TenantId ?? "",
                CaptainId = captain.Id,
                Runtime = captain.Runtime,
                SessionId = sessionId,
                Turns = same ? current!.Turns + 1 : 1,
                LastSequence = lastSequence,
                ReportedCostUsd = reportedCostUsd ?? (same ? current!.ReportedCostUsd : null),
                CreatedUtc = same ? current!.CreatedUtc : now,
                LastUpdateUtc = now
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Forget the session of a conversation, so its next turn runs fresh.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="standingOrderId">The standing order whose wake the turn runs, which keeps a session of its own, or null for the conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task ForgetAsync(string conversationId, string? standingOrderId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(conversationId)) return;
            try
            {
                await _Database.RunSessions.DeleteAsync(Kind(standingOrderId), standingOrderId ?? conversationId, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not forget the session of " + (standingOrderId ?? conversationId) + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Record on a turn whether it continued a session and how long its prompt was. A failure is logged.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="resumed">Whether it continued a session.</param>
        /// <param name="promptChars">Characters of the prompt sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task MarkAsync(string turnId, bool resumed, int promptChars, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) return;
            try
            {
                await _Database.RunSessions.MarkTurnAsync(turnId, new TurnSessionMark { Resumed = resumed, PromptChars = promptChars }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not mark turn " + turnId + ": " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private static RunSessionOwnerEnum Kind(string? standingOrderId)
        {
            return standingOrderId == null ? RunSessionOwnerEnum.Conversation : RunSessionOwnerEnum.StandingOrder;
        }

        #endregion
    }
}
