namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Which backup protects an upgrade to 2.0 (AG-1.6).
    /// </summary>
    internal sealed class SqliteUpgradeBackupOutcome
    {
        /// <summary>
        /// Folder of the backup.
        /// </summary>
        internal string Folder { get; }

        /// <summary>
        /// Whether an interrupted run of the same upgrade took it.
        /// </summary>
        internal bool Resumed { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="folder">Folder of the backup.</param>
        /// <param name="resumed">Whether an interrupted run of the same upgrade took it.</param>
        /// <exception cref="ArgumentNullException">The folder is missing.</exception>
        internal SqliteUpgradeBackupOutcome(string folder, bool resumed)
        {
            Folder = folder ?? throw new ArgumentNullException(nameof(folder));
            Resumed = resumed;
        }
    }
}
