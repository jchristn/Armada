namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Remote employees and peers (AG-4.12 to AG-4.15): how often Agent Cards are fetched again, how long work sent to an
    /// agent may take, and which private networks an agent may be on.
    /// </summary>
    public class RemoteEmployeeSettings
    {
        private int _CardRefreshMinutes = 60;
        private int _TaskTimeoutSeconds = 600;
        private int _PollIntervalMs = 2000;
        private int _MaxRecoveries = 3;
        private int _SweepIntervalSeconds = 60;
        private int _ToolCallWaitSeconds = 20;

        /// <summary>
        /// Minutes between two fetches of a remote employee's Agent Card, 1 to 10080. Default 60.
        /// </summary>
        public int CardRefreshMinutes
        {
            get => _CardRefreshMinutes;
            set => _CardRefreshMinutes = value >= 1 && value <= 10080 ? value : throw new ArgumentOutOfRangeException(nameof(CardRefreshMinutes), "Must be in range [1, 10080].");
        }

        /// <summary>
        /// Seconds a task sent to a remote employee may take before Armada cancels it, 5 to 86400. Default 600.
        /// </summary>
        public int TaskTimeoutSeconds
        {
            get => _TaskTimeoutSeconds;
            set => _TaskTimeoutSeconds = value >= 5 && value <= 86400 ? value : throw new ArgumentOutOfRangeException(nameof(TaskTimeoutSeconds), "Must be in range [5, 86400].");
        }

        /// <summary>
        /// Milliseconds between two reads of a task that an agent neither streams nor pushes, 100 to 60000. Default 2000.
        /// </summary>
        public int PollIntervalMs
        {
            get => _PollIntervalMs;
            set => _PollIntervalMs = value >= 100 && value <= 60000 ? value : throw new ArgumentOutOfRangeException(nameof(PollIntervalMs), "Must be in range [100, 60000].");
        }

        /// <summary>
        /// Times a stage is sent again after its remote employee could not be reached, 0 to 10. Default 3. Counted apart from
        /// every other cause of recovery.
        /// </summary>
        public int MaxRecoveries
        {
            get => _MaxRecoveries;
            set => _MaxRecoveries = value >= 0 && value <= 10 ? value : throw new ArgumentOutOfRangeException(nameof(MaxRecoveries), "Must be in range [0, 10].");
        }

        /// <summary>
        /// Seconds between two sweeps that expire announcements and fetch due cards, 5 to 3600. Default 60.
        /// </summary>
        public int SweepIntervalSeconds
        {
            get => _SweepIntervalSeconds;
            set => _SweepIntervalSeconds = value >= 5 && value <= 3600 ? value : throw new ArgumentOutOfRangeException(nameof(SweepIntervalSeconds), "Must be in range [5, 3600].");
        }

        /// <summary>
        /// Seconds a call of an employee tool waits for the task to end before it answers with the task to follow, 0 to 120.
        /// Default 20.
        /// </summary>
        public int ToolCallWaitSeconds
        {
            get => _ToolCallWaitSeconds;
            set => _ToolCallWaitSeconds = value >= 0 && value <= 120 ? value : throw new ArgumentOutOfRangeException(nameof(ToolCallWaitSeconds), "Must be in range [0, 120].");
        }
    }
}
