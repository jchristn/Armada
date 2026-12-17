namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The body of an <see cref="UpgradeReport"/>. Stored as one document and read as one.
    /// </summary>
    public class UpgradeReportDetail
    {
        /// <summary>
        /// Every persona and the employee it became.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<UpgradeMovedEmployee> Employees { get; set; } = new List<UpgradeMovedEmployee>();

        /// <summary>
        /// Rows moved or filled, by what they are.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<UpgradeCount> Counts { get; set; } = new List<UpgradeCount>();

        /// <summary>
        /// What could not be kept exactly and what to do.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<UpgradeFinding> Findings { get; set; } = new List<UpgradeFinding>();

        /// <summary>
        /// What did not match when the last start stopped, one line each. Empty after the upgrade has finished.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> Mismatches { get; set; } = new List<string>();

        /// <summary>
        /// Old tables and columns that were dropped.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Dropped { get; set; } = new List<string>();

        /// <summary>
        /// Files that hold tokens and keys of the old version in the clear.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> ClearTextFiles { get; set; } = new List<string>();
    }
}
