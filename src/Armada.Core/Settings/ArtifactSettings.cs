namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Artifacts (AG-6.9): the largest artifact and the most bytes one lineage may store.
    /// </summary>
    public class ArtifactSettings
    {
        #region Public-Members

        /// <summary>
        /// Smallest limit: 1 KiB.
        /// </summary>
        public const long MinBytes = 1024L;

        /// <summary>
        /// Largest artifact in bytes, 1 KiB upward. Default 64 MiB.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 KiB.</exception>
        public long MaxBytes
        {
            get { return _MaxBytes; }
            set
            {
                if (value < MinBytes) throw new ArgumentOutOfRangeException(nameof(MaxBytes), "MaxBytes must be at least 1 KiB.");
                _MaxBytes = value;
            }
        }

        /// <summary>
        /// Most bytes the artifacts of one lineage may hold together, 1 KiB upward. Default 1 GiB.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 KiB.</exception>
        public long MaxBytesPerLineage
        {
            get { return _MaxBytesPerLineage; }
            set
            {
                if (value < MinBytes) throw new ArgumentOutOfRangeException(nameof(MaxBytesPerLineage), "MaxBytesPerLineage must be at least 1 KiB.");
                _MaxBytesPerLineage = value;
            }
        }

        #endregion

        #region Private-Members

        private long _MaxBytes = 64L * 1024L * 1024L;
        private long _MaxBytesPerLineage = 1024L * 1024L * 1024L;

        #endregion
    }
}
