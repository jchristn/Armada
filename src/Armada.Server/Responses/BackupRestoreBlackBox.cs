namespace Armada.Server.Responses
{
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Black box records in a restored backup.
    /// </summary>
    public class BackupRestoreBlackBox
    {
        /// <summary>
        /// Entries whose objects are in the database.
        /// </summary>
        public long DatabaseEntries { get; set; } = 0;

        /// <summary>
        /// Entries whose objects are outside the backup.
        /// </summary>
        public long ExternalEntries { get; set; } = 0;

        /// <summary>
        /// Where those objects are.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One entry for each storage target")]
        public List<BlackBoxStorageTargetUsage> ExternalTargets { get; set; } = new List<BlackBoxStorageTargetUsage>();

        /// <summary>
        /// The first entries whose objects are outside the backup.
        /// </summary>
        [CollectionBound(100, Reason = "The restore lists at most 100")]
        public List<string> ExternalEntryIds { get; set; } = new List<string>();

        /// <summary>
        /// True when there are more than the list holds.
        /// </summary>
        public bool ExternalEntryIdsTruncated { get; set; } = false;

        /// <summary>
        /// Summary for a person.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
