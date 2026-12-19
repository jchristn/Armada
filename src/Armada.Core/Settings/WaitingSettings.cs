namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// What happens to a mission while it waits for an answer (AG-7.8): how long its dock is kept, and when its manager is told.
    /// </summary>
    public class WaitingSettings
    {
        /// <summary>
        /// Minutes the dock of a waiting mission is kept, 0 to 10080. Its work is committed when it begins to wait, and once more
        /// before the dock is given back; the next run gets a dock built from the branch. 0 gives the dock back at once.
        /// </summary>
        public int DockKeepMinutes
        {
            get => _DockKeepMinutes;
            set => _DockKeepMinutes = Math.Clamp(value, 0, 10080);
        }

        /// <summary>
        /// Minutes after which the manager of a waiting mission's employee is told that it waits, 0 to 43200. 0 tells nobody.
        /// Needs You names a repository whose merges wait for a remote that cannot be reached after the same time.
        /// </summary>
        public int ManagerNoticeMinutes
        {
            get => _ManagerNoticeMinutes;
            set => _ManagerNoticeMinutes = Math.Clamp(value, 0, 43200);
        }

        private int _DockKeepMinutes = 30;
        private int _ManagerNoticeMinutes = 60;
    }
}
