namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The Data of a refused or unfinished factory reset (<c>POST /api/v1/server/reset</c>).
    /// </summary>
    public class FactoryResetErrorDetail
    {
        /// <summary>
        /// Code of a reset refused because the database is not SQLite.
        /// </summary>
        public const string SqliteOnlyCode = "FactoryResetSqliteOnly";

        /// <summary>
        /// Code of a reset refused because captains are working.
        /// </summary>
        public const string WorkRunningCode = "FactoryResetWorkRunning";

        /// <summary>
        /// Code of a reset that stopped part way.
        /// </summary>
        public const string IncompleteCode = "FactoryResetIncomplete";

        /// <summary>
        /// FactoryResetSqliteOnly, FactoryResetWorkRunning or FactoryResetIncomplete.
        /// </summary>
        public string Code { get; set; } = "";

        /// <summary>
        /// What the reset did before it stopped: database, docks, repos, logs. Empty when it changed nothing.
        /// </summary>
        [CollectionBound(4, Reason = "One entry for each thing a reset deletes")]
        public List<string> Deleted { get; set; } = new List<string>();

        /// <summary>
        /// What the reset could not do, or null.
        /// </summary>
        public string? Failed { get; set; } = null;
    }
}
