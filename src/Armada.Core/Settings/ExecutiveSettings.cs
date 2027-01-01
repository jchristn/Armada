namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Settings for conversations (history window, proposal expiry, work tracking, milestone
    /// narration, result reports, turn timeout, and the captains that answer). All values apply live.
    /// </summary>
    public class ExecutiveSettings
    {
        #region Public-Members

        /// <summary>
        /// Number of most recent messages replayed to the captain as conversation history each turn; older history is
        /// represented by the conversation summary. Default 20, minimum 2, maximum 200; out-of-range values are clamped.
        /// </summary>
        public int HistoryTurns
        {
            get => _HistoryTurns;
            set => _HistoryTurns = value < 2 ? 2 : (value > 200 ? 200 : value);
        }

        /// <summary>
        /// Seconds between work-tracker sweeps of every active tracked item (change notifications are also handled
        /// immediately). Default 5, minimum 2, maximum 300; out-of-range values are clamped.
        /// </summary>
        public int TrackerIntervalSeconds
        {
            get => _TrackerIntervalSeconds;
            set => _TrackerIntervalSeconds = value < 2 ? 2 : (value > 300 ? 300 : value);
        }

        /// <summary>
        /// When true, milestone messages are written by the conversation's captain when it is idle; otherwise (or on timeout
        /// or failure) a deterministic sentence is posted. Default true.
        /// </summary>
        public bool NarrateMilestones { get; set; } = true;

        /// <summary>
        /// When true (the default), and the conversation has a captain, a short follow-up captain turn reports the outcome of
        /// tracked work in the conversation after its final milestone (a WorkReport message): it runs once per tracked item,
        /// waits for a running turn to end, and is skipped when the user posted a message after the work finished or the
        /// thread was archived or deleted. When false only the final milestone, which always carries the outcome, is
        /// posted.
        /// </summary>
        public bool ReportResultsOnCompletion { get; set; } = true;

        /// <summary>
        /// Seconds a milestone narration may take before the deterministic sentence is used instead. Default 60,
        /// minimum 10, maximum 600; out-of-range values are clamped.
        /// </summary>
        public int NarrationTimeoutSeconds
        {
            get => _NarrationTimeoutSeconds;
            set => _NarrationTimeoutSeconds = value < 10 ? 10 : (value > 600 ? 600 : value);
        }

        /// <summary>
        /// Minutes a captain turn may run before it is stopped and marked failed. Default 15, minimum 1, maximum 120;
        /// out-of-range values are clamped.
        /// </summary>
        public int TurnTimeoutMinutes
        {
            get => _TurnTimeoutMinutes;
            set => _TurnTimeoutMinutes = value < 1 ? 1 : (value > 120 ? 120 : value);
        }

        /// <summary>
        /// When true, a conversation whose captain runs Claude Code on the Admiral's host continues the harness session of its
        /// last completed turn (<c>--resume</c>) and sends only what is new, instead of the whole prompt with the history
        /// (AG-5.13). A turn whose session cannot be resumed runs fresh with the full prompt. Other harnesses, and turns on a
        /// Harbor, always run fresh. Default false.
        /// </summary>
        public bool ResumeSessions { get; set; } = false;

        /// <summary>
        /// Captains that answer conversation turns (chat, disputes, assignments and requests, consults, milestone texts) when
        /// neither the conversation nor the employee names one, in the order they are tried. Empty, the default, lets any
        /// usable captain answer. An entry that is not valid, or names a captain that is gone, matches nobody. Missions do not
        /// read it. Never null.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> CaptainPriorities
        {
            get => _CaptainPriorities;
            set => _CaptainPriorities = value ?? new List<EmployeeCaptainPriority>();
        }

        /// <summary>
        /// What a turn does when no captain of <see cref="CaptainPriorities"/> is free: <c>Wait</c> (the default) waits and
        /// never uses another captain, <c>UseEligibleCaptain</c> tries the others after the listed ones. An unknown value is
        /// read as <c>Wait</c>.
        /// </summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion
        {
            get => _PriorityExhaustion;
            set => _PriorityExhaustion = Enum.IsDefined(value) ? value : EmployeePriorityExhaustionEnum.Wait;
        }

        #endregion

        #region Private-Members

        private int _HistoryTurns = 20;
        private int _TrackerIntervalSeconds = 5;
        private int _NarrationTimeoutSeconds = 60;
        private int _TurnTimeoutMinutes = 15;
        private List<EmployeeCaptainPriority> _CaptainPriorities = new List<EmployeeCaptainPriority>();
        private EmployeePriorityExhaustionEnum _PriorityExhaustion = EmployeePriorityExhaustionEnum.Wait;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public ExecutiveSettings()
        {
        }

        #endregion
    }
}
