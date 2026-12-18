namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What the What Changed page shows one person after an upgrade (AG-2.31).
    /// </summary>
    public class UpgradeReportPage
    {
        /// <summary>
        /// The finished upgrade, or null when this installation was never upgraded.
        /// </summary>
        public UpgradeReport? Report { get; set; } = null;

        /// <summary>
        /// Whether the client should open the page by itself: the person used the older version and has not seen the page in
        /// this kind of client.
        /// </summary>
        public bool Show { get; set; } = false;

        /// <summary>
        /// Whether details were left out because the caller does not administer the whole server.
        /// </summary>
        public bool Restricted { get; set; } = false;

        /// <summary>
        /// The caller's Harbors that take no work until a newer Harbor is installed, read now and not from the report.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<UpgradeHarbor> Harbors { get; set; } = new List<UpgradeHarbor>();
    }
}
