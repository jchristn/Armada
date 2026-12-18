namespace Armada.Core.Settings
{
    /// <summary>
    /// Settings for conversations that are not about one executive's turns (AG-3.13). Values apply live.
    /// </summary>
    public class ConversationSettings
    {
        /// <summary>
        /// Shortest idle time a reading dock may be given, in minutes.
        /// </summary>
        public const int MinReadingDockIdleMinutes = 5;

        /// <summary>
        /// Longest idle time a reading dock may be given, in minutes (seven days).
        /// </summary>
        public const int MaxReadingDockIdleMinutes = 10080;

        /// <summary>
        /// Minutes a conversation on a vessel may go without a message before its reading dock (the checkout its turns
        /// read) is reclaimed. The next turn checks the vessel out again. Default 120, clamped to 5 to 10,080.
        /// </summary>
        public int ReadingDockIdleMinutes
        {
            get => _ReadingDockIdleMinutes;
            set => _ReadingDockIdleMinutes = value < MinReadingDockIdleMinutes ? MinReadingDockIdleMinutes : (value > MaxReadingDockIdleMinutes ? MaxReadingDockIdleMinutes : value);
        }

        private int _ReadingDockIdleMinutes = 120;
    }
}
