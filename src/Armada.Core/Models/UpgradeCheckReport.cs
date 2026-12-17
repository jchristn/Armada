namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What an upgrade to 2.0 would do to an installation, found without changing anything (AG-1.7).
    /// </summary>
    public class UpgradeCheckReport
    {
        /// <summary>
        /// Whether the database still has to go through the upgrade to 2.0.
        /// </summary>
        public bool UpgradePending { get; set; } = false;

        /// <summary>
        /// Schema version of the database; 0 when there is none yet.
        /// </summary>
        public int CurrentSchemaVersion { get; set; } = 0;

        /// <summary>
        /// Schema version this build migrates to.
        /// </summary>
        public int TargetSchemaVersion { get; set; } = 0;

        /// <summary>
        /// Rows the upgrade would move or fill.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<UpgradeCount> Moves { get; set; } = new List<UpgradeCount>();

        /// <summary>
        /// Tables and columns the upgrade would drop.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Drops { get; set; } = new List<string>();

        /// <summary>
        /// What it could not keep, what to change, and what stops it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<UpgradeFinding> Findings { get; set; } = new List<UpgradeFinding>();

        /// <summary>
        /// The findings that stop the upgrade.
        /// </summary>
        /// <returns>The blockers; empty when the upgrade can start.</returns>
        public List<UpgradeFinding> Blockers()
        {
            return Findings.Where(f => f.Severity == UpgradeFindingSeverityEnum.Blocker).ToList();
        }
    }
}
