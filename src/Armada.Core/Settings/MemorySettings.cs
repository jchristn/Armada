namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Employee memory (AG-5.1, AG-5.2): the size of each employee's pinned set and whether lessons are written when a lineage
    /// closes.
    /// </summary>
    public class MemorySettings
    {
        private int _PinnedNotesPerEmployee = 10;
        private int _PinnedBytesPerEmployee = 4096;
        private int _LessonMaxBytes = 1024;

        /// <summary>
        /// Most notes one employee may have pinned, its own, its team's and its organization's together. 1 to 50, default 10.
        /// </summary>
        public int PinnedNotesPerEmployee
        {
            get => _PinnedNotesPerEmployee;
            set
            {
                if (value < 1 || value > 50) throw new ArgumentOutOfRangeException(nameof(PinnedNotesPerEmployee), "PinnedNotesPerEmployee must be between 1 and 50.");
                _PinnedNotesPerEmployee = value;
            }
        }

        /// <summary>
        /// Most bytes (UTF-8) of the pinned notes one employee owns. This is also the size of the pinned notes section of a
        /// prompt in the Current variant; Lean gets half and Compact a quarter. 256 to 32768, default 4096.
        /// </summary>
        public int PinnedBytesPerEmployee
        {
            get => _PinnedBytesPerEmployee;
            set
            {
                if (value < 256 || value > 32768) throw new ArgumentOutOfRangeException(nameof(PinnedBytesPerEmployee), "PinnedBytesPerEmployee must be between 256 and 32768.");
                _PinnedBytesPerEmployee = value;
            }
        }

        /// <summary>
        /// Whether the Recorder writes lessons into the memories of the employees that took part when a lineage closes. Default true.
        /// </summary>
        public bool LessonsAtLineageClose { get; set; } = true;

        /// <summary>
        /// Most bytes (UTF-8) of one lesson. 128 to 8192, default 1024.
        /// </summary>
        public int LessonMaxBytes
        {
            get => _LessonMaxBytes;
            set
            {
                if (value < 128 || value > 8192) throw new ArgumentOutOfRangeException(nameof(LessonMaxBytes), "LessonMaxBytes must be between 128 and 8192.");
                _LessonMaxBytes = value;
            }
        }
    }
}
