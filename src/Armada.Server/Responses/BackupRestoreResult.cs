namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to restoring a backup.
    /// </summary>
    public class BackupRestoreResult
    {
        /// <summary>
        /// Always restored.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The safety backup written before the restore.
        /// </summary>
        public string BackupPath { get; set; } = "";

        /// <summary>
        /// Schema version of the restored database.
        /// </summary>
        public int SchemaVersion { get; set; } = 0;

        /// <summary>
        /// What to do next, for a person.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// Black box records in the backup.
        /// </summary>
        public BackupRestoreBlackBox BlackBox { get; set; } = new BackupRestoreBlackBox();
    }
}
