namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to purging a merge queue entry.
    /// </summary>
    public class MergeEntryPurgeResult
    {
        /// <summary>
        /// Always purged.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The entry.
        /// </summary>
        public string EntryId { get; set; } = "";
    }
}
