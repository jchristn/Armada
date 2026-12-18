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
            new GuardRule(GuardEnum.DelegationDepth, "assignments nested inside assignments", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.RetuneInterval, "self-initiated retunes of one employee in the interval", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.RetuneOscillation, "a retune back to an earlier definition", GuardActionEnum.RequestApproval),
            new GuardRule(GuardEnum.ShadowReplays, "missions replayed in one shadow run", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.TreeDepth, "levels below the root executive", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.Span, "direct reports of one manager", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.Headcount, "employees in the organization", GuardActionEnum.RequestApproval),
            new GuardRule(GuardEnum.HireRate, "hires by one manager today", GuardActionEnum.RequestApproval),
            new GuardRule(GuardEnum.HopLimit, "hops from the root of the lineage", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.ConsultStack, "consults nested inside consults", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.ConsultTime, "minutes a consult has taken", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.ThreadSize, "messages in one thread", GuardActionEnum.Refuse),
            new GuardRule(GuardEnum.SendRate, "messages and consults sent in a minute", GuardActionEnum.Refuse)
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
