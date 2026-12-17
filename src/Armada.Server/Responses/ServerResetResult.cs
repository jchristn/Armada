namespace Armada.Server.Responses
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Reply to a factory reset.
    /// </summary>
    public class ServerResetResult
    {
        /// <summary>
        /// Always reset_complete.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// What was deleted, for a person.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// What was deleted: logs, docks, repos, database.
        /// </summary>
        [CollectionBound(4, Reason = "One entry for each thing a reset deletes")]
        public List<string> Deleted { get; set; } = new List<string>();
    }
}
