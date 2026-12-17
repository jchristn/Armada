namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The upgrade to 2.0 did not start, and nothing was changed (AG-1.6): another process holds the SQLite database, or
    /// the backup did not pass its integrity check. The message says what to do.
    /// </summary>
    public class MigrationStoppedException : InvalidOperationException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What stopped the upgrade and what to do about it.</param>
        /// <param name="innerException">Cause, or null.</param>
        public MigrationStoppedException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
