namespace Test.Shared.Suites.Tui.Bodies
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Ask group of PUT /api/v1/settings; nullable so an absent field reads as null (the production defaults would mask it).
    /// </summary>
    public class ServerSettingsAskBody
    {
        #region Public-Members

        /// <summary>
        /// Whether the captain reports the outcome of finished work.
        /// </summary>
        public bool? ReportResultsOnCompletion { get; set; } = null;

        /// <summary>
        /// Whether milestones are narrated.
        /// </summary>
        public bool? NarrateMilestones { get; set; } = null;

        /// <summary>
        /// History turns.
        /// </summary>
        public int? HistoryTurns { get; set; } = null;

        /// <summary>
        /// Turn timeout in minutes.
        /// </summary>
        public int? TurnTimeoutMinutes { get; set; } = null;

        /// <summary>
        /// Whether sessions are resumed.
        /// </summary>
        public bool? ResumeSessions { get; set; } = null;

        /// <summary>
        /// Captains for conversations and disputes.
        /// </summary>
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// What a turn does when no listed captain is free.
        /// </summary>
        public string? PriorityExhaustion { get; set; } = null;

        #endregion
    }
}
