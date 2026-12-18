namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What every guard counts and does. A guard exists when it has a row here. Limits come from GuardSettings.
    /// </summary>
    public static class GuardDecisionTable
    {
        /// <summary>
        /// The rows.
        /// </summary>
        public static IReadOnlyList<GuardRule> Rows { get; } = new List<GuardRule>
        {
            new GuardRule(GuardEnum.LineageWork, "turns and missions under one root", GuardActionEnum.FreezeLineage),
            new GuardRule(GuardEnum.LineageAge, "days since the root was opened", GuardActionEnum.FreezeLineage),
            new GuardRule(GuardEnum.RootsOpened, "lineages the organization opened by itself today", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.RunsPerDay, "turns and missions in the organization today", GuardActionEnum.FreezeOrganization),
            new GuardRule(GuardEnum.DelegationDepth, "assignments nested inside assignments", GuardActionEnum.Refuse)
        };

        /// <summary>
        /// The row of a guard.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <returns>The row.</returns>
        public static GuardRule For(GuardEnum guard)
        {
            return Rows.Single(r => r.Guard == guard);
        }
    }
}
