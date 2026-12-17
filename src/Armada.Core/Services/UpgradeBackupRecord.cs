namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The file <see cref="SqliteUpgradeBackup"/> writes beside a kept backup once the copy has passed its integrity check
    /// (AG-1.6). It holds no secret; the copy does.
    /// </summary>
    public sealed class UpgradeBackupRecord
    {
        /// <summary>
        /// Full path of the database that was copied.
        /// </summary>
        public string DatabasePath { get; set; } = string.Empty;

        /// <summary>
        /// File name of the copy, in the same folder as this record.
        /// </summary>
        public string BackupFile { get; set; } = string.Empty;

        /// <summary>
        /// Schema version of the copy.
        /// </summary>
        public int FromVersion { get; set; } = 0;

        /// <summary>
        /// Schema version the upgrade was going to.
        /// </summary>
        public int TargetVersion { get; set; } = 0;

        /// <summary>
        /// SHA-256 of the copy, without the header fields that change when no content does.
        /// </summary>
        public string ContentSha256 { get; set; } = string.Empty;

        /// <summary>
        /// When the backup was taken, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.MinValue;

        /// <summary>
        /// When the upgrade it protects finished, in UTC; null while it has not.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
