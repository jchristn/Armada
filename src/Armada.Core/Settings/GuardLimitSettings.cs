namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// One guard: whether it is on, and its limit.
    /// </summary>
    public class GuardLimitSettings
    {
        private int _Limit = 1;

        /// <summary>
        /// Whether the guard is on.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The limit, at least 1.
        /// </summary>
        public int Limit
        {
            get => _Limit;
            set => _Limit = Math.Max(1, value);
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        public GuardLimitSettings()
        {
        }

        /// <summary>
        /// Instantiate with a limit.
        /// </summary>
        /// <param name="limit">The limit.</param>
        public GuardLimitSettings(int limit)
        {
            Limit = limit;
        }
    }
}
