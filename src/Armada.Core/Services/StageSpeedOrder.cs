namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Ordering keys for observed stage speed inside a routing bucket (R17-5.18). Under
    /// <see cref="CaptainSelectionStrategyEnum.Fastest"/> speed is the first key and captains without enough completed
    /// stages of the employee come last. Under every other strategy speed only breaks a tie between captains that are
    /// otherwise equal, and only when every captain in the pool has a speed, so a pool without statistics keeps the 1.6.0
    /// order. A bucket never gains or loses a captain here: strict pins and explicit captain choices are untouched.
    /// Pure and thread safe.
    /// </summary>
    internal static class StageSpeedOrder
    {
        internal static long Primary(CaptainEligibilityContext context, Captain captain)
        {
            if (context.Routing.Strategy != CaptainSelectionStrategyEnum.Fastest) return 0;
            return context.StageSpeeds.TryGetValue(captain.Id, out long p50) ? p50 : Int64.MaxValue;
        }

        internal static Func<Captain, long> TieBreak(CaptainEligibilityContext context, IEnumerable<Captain> pool)
        {
            List<Captain> captains = pool.ToList();
            bool comparable = context.Routing.Strategy != CaptainSelectionStrategyEnum.Fastest && captains.Count > 1
                && captains.All(c => context.StageSpeeds.ContainsKey(c.Id));
            return (Captain captain) => comparable ? context.StageSpeeds[captain.Id] : 0;
        }

        // When speed decided between the chosen captain and the runner-up of its bucket: the sentence for the routing
        // event, for example "chosen over gate-qwen: p50 1.2 min vs. 38 min for Test Engineer", or null.
        internal static string? Explain(CaptainEligibilityContext context, CaptainRoutingBucket bucket, Captain chosen)
        {
            if (bucket.Captains.Count < 2 || bucket.Captains[0].Id != chosen.Id) return null;
            Captain runnerUp = bucket.Captains[1];
            if (!context.StageSpeeds.TryGetValue(chosen.Id, out long chosenP50)) return null;
            bool fastest = context.Routing.Strategy == CaptainSelectionStrategyEnum.Fastest;
            bool runnerKnown = context.StageSpeeds.TryGetValue(runnerUp.Id, out long runnerP50);
            if (!fastest)
            {
                // A tie-break decided only when everything ahead of speed in the order was equal.
                if (!runnerKnown || runnerP50 <= chosenP50 || chosen.ActiveMissionCount != runnerUp.ActiveMissionCount) return null;
                bool chosenScored = context.OutcomeScores.TryGetValue(chosen.Id, out EmployeeOutcomeScore? chosenScore);
                bool runnerScored = context.OutcomeScores.TryGetValue(runnerUp.Id, out EmployeeOutcomeScore? runnerScore);
                if (chosenScored != runnerScored || (chosenScored && chosenScore!.Score != runnerScore!.Score)) return null;
            }
            else if (runnerKnown && runnerP50 <= chosenP50) return null;

            string employee = String.IsNullOrEmpty(context.RoutingEmployeeName) ? "this stage" : context.RoutingEmployeeName;
            return "chosen over " + runnerUp.Name + ": p50 " + StageSpeedService.Describe(chosenP50) + " vs. "
                + (runnerKnown ? StageSpeedService.Describe(runnerP50) : "no data") + " for " + employee;
        }
    }
}
