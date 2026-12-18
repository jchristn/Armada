namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// How Armada delivers to notification endpoints (AG-5.11), and when an overdue mission and an exhausted pool become events.
    /// </summary>
    public class NotificationEndpointSettings
    {
        private int _MissionOverdueMinutes = 120;
        private int _PoolExhaustedMinutes = 10;
        private int _MaxAttempts = 5;
        private int _RequestTimeoutSeconds = 10;

        /// <summary>
        /// Minutes a mission runs before mission.overdue is raised for it, 5 to 10,080.
        /// </summary>
        public int MissionOverdueMinutes
        {
            get => _MissionOverdueMinutes;
            set => _MissionOverdueMinutes = Math.Clamp(value, 5, 10080);
        }

        /// <summary>
        /// Minutes missions wait with no free captain before pool.exhausted is raised, 1 to 1,440.
        /// </summary>
        public int PoolExhaustedMinutes
        {
            get => _PoolExhaustedMinutes;
            set => _PoolExhaustedMinutes = Math.Clamp(value, 1, 1440);
        }

        /// <summary>
        /// Attempts of one delivery before it is Failed, 1 to 10. They are spaced 30 seconds, 2, 10 and 30 minutes, then hourly.
        /// </summary>
        public int MaxAttempts
        {
            get => _MaxAttempts;
            set => _MaxAttempts = Math.Clamp(value, 1, 10);
        }

        /// <summary>
        /// Seconds one request may take, 1 to 60.
        /// </summary>
        public int RequestTimeoutSeconds
        {
            get => _RequestTimeoutSeconds;
            set => _RequestTimeoutSeconds = Math.Clamp(value, 1, 60);
        }
    }
}
