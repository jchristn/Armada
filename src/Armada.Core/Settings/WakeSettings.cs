namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Bounds of standing orders and the wake scheduler (AG-5.6). An order's own minimum and maximum interval sit inside them.
    /// </summary>
    public class WakeSettings
    {
        #region Public-Members

        /// <summary>
        /// The floor no interval goes under, in minutes. An order that asks for less is refused with a message that names it.
        /// </summary>
        public const int FloorMinutes = 5;

        /// <summary>
        /// The ceiling no interval goes over, in hours: seven days.
        /// </summary>
        public const int CeilingHours = 168;

        /// <summary>
        /// The minimum interval of an order that sets none, in minutes. At least <see cref="FloorMinutes"/>. Default 15.
        /// </summary>
        public int MinIntervalMinutes
        {
            get => _MinIntervalMinutes;
            set => _MinIntervalMinutes = Math.Clamp(value, FloorMinutes, CeilingHours * 60);
        }

        /// <summary>
        /// The longest interval of an order that sets none, in hours, which is where backoff stops. 1 to
        /// <see cref="CeilingHours"/>. Default 24.
        /// </summary>
        public int MaxIntervalHours
        {
            get => _MaxIntervalHours;
            set => _MaxIntervalHours = Math.Clamp(value, 1, CeilingHours);
        }

        /// <summary>
        /// Wakes of one tenant that run at once. The others that are due wait for a place, earliest first. A wake
        /// whose turn waits for a captain takes no place, and counts again when a captain is free: never more run than this. 1 to 64. Default 4.
        /// </summary>
        public int MaxConcurrent
        {
            get => _MaxConcurrent;
            set => _MaxConcurrent = Math.Clamp(value, 1, 64);
        }

        /// <summary>
        /// Whether this Admiral runs the wake scheduler. Default true. One Admiral holds the scheduler's lease at a time, so
        /// turning it off is needed only to keep an Admiral from ever taking the lease.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The most one-time wakes that may wait for one employee: 1 to 100, 10 by default.
        /// </summary>
        public int MaxWaitingPerEmployee
        {
            get => _MaxWaitingPerEmployee;
            set => _MaxWaitingPerEmployee = Math.Clamp(value, 1, 100);
        }

        #endregion

        #region Private-Members

        private int _MinIntervalMinutes = 15;
        private int _MaxIntervalHours = 24;
        private int _MaxConcurrent = 4;
        private int _MaxWaitingPerEmployee = 10;

        #endregion
    }
}
