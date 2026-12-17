namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What one employee captain priority row matches right now (UX1-24): the captains it selects, how many of them pass
    /// the router's eligibility rules, and how many of those have a free slot. Not thread safe.
    /// </summary>
    public class EmployeePriorityMatch
    {
        #region Public-Members

        /// <summary>
        /// Zero-based position of the row in the priority list.
        /// </summary>
        public int Index { get; set; } = 0;

        /// <summary>
        /// The matcher that was evaluated.
        /// </summary>
        public EmployeeCaptainPriority Priority { get; set; } = new EmployeeCaptainPriority();

        /// <summary>
        /// Whether the router draws from this row at all: false for every row after the first when the employee waits for
        /// its first priority (WaitForFirstPriority).
        /// </summary>
        public bool Considered { get; set; } = true;

        /// <summary>
        /// Captains in the caller's scope whose fields all match the row, whatever their state. Minimum 0.
        /// </summary>
        public int MatchCount
        {
            get => _MatchCount;
            set => _MatchCount = Math.Max(0, value);
        }

        /// <summary>
        /// Matching captains that pass the router's eligibility rules for this employee now (active, not quarantined,
        /// login signed in and active, envelope, tier and employee fences, priority policy). Busy captains still count.
        /// Minimum 0.
        /// </summary>
        public int EligibleCount
        {
            get => _EligibleCount;
            set => _EligibleCount = Math.Max(0, value);
        }

        /// <summary>
        /// Eligible captains that could start work right now: a free mission slot and within every capacity limit
        /// (runtime, endpoint and login concurrency). Minimum 0.
        /// </summary>
        public int FreeCount
        {
            get => _FreeCount;
            set => _FreeCount = Math.Max(0, value);
        }

        /// <summary>
        /// Why no matching captain is free, or null when one is: NoMatchingCaptain, NotConsidered, the most common
        /// eligibility reason code among the matching captains (for example CaptainInactive or LoginSignedOut), the
        /// capacity reason (for example LoginConcurrencyLimit), or NoIdleCaptain when every eligible captain is busy.
        /// </summary>
        public string? ReasonCode { get; set; } = null;

        #endregion

        #region Private-Members

        private int _MatchCount = 0;
        private int _EligibleCount = 0;
        private int _FreeCount = 0;

        #endregion
    }
}
