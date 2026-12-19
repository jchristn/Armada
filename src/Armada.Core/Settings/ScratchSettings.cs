namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Scratch workspaces (AG-6.8): how long one is kept after its lineage closes, and how large one may grow.
    /// </summary>
    public class ScratchSettings
    {
        #region Public-Members

        /// <summary>
        /// Smallest size cap: 1 MiB.
        /// </summary>
        public const long MinMaxBytes = 1024L * 1024L;

        /// <summary>
        /// Largest size cap: 1 TiB.
        /// </summary>
        public const long MaxMaxBytes = 1024L * 1024L * 1024L * 1024L;

        /// <summary>
        /// Days a scratch workspace is kept after its lineage closes, 0 to 365. Default 7. A persistent workspace has no expiry.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 0 to 365.</exception>
        public int RetentionDays
        {
            get { return _RetentionDays; }
            set
            {
                if (value < 0 || value > 365) throw new ArgumentOutOfRangeException(nameof(RetentionDays), "RetentionDays must be 0 to 365.");
                _RetentionDays = value;
            }
        }

        /// <summary>
        /// Largest size of one scratch workspace in bytes, 1 MiB to 1 TiB. Default 1 GiB.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 1 MiB to 1 TiB.</exception>
        public long MaxBytes
        {
            get { return _MaxBytes; }
            set
            {
                if (value < MinMaxBytes || value > MaxMaxBytes) throw new ArgumentOutOfRangeException(nameof(MaxBytes), "MaxBytes must be 1 MiB to 1 TiB.");
                _MaxBytes = value;
            }
        }

        #endregion

        #region Private-Members

        private int _RetentionDays = 7;
        private long _MaxBytes = 1024L * 1024L * 1024L;

        #endregion
    }
}
