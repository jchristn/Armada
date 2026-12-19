namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Posts where outsiders read (AG-8.18).
    /// </summary>
    public class OutwardSettings
    {
        /// <summary>
        /// Most posts to one channel in an hour, whoever makes them, between 1 and 1000. Default 20. An authority item can allow
        /// an employee fewer.
        /// </summary>
        public int MaxPostsPerHour
        {
            get => _MaxPostsPerHour;
            set => _MaxPostsPerHour = value < 1 || value > 1000 ? throw new ArgumentOutOfRangeException(nameof(MaxPostsPerHour), "Use 1 to 1000.") : value;
        }

        /// <summary>
        /// Whether a post of an employee ends with a line that says an agent wrote it. Default true.
        /// </summary>
        public bool Footer { get; set; } = true;

        private int _MaxPostsPerHour = 20;
    }
}
