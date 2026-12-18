namespace Armada.Core.Services.Routing
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who chose the captain of a mission (AG-6.5), from what the mission carries and where its routing target came from.
    /// A tier-up is the ladder's choice; a target the dispatching employee set is the executive's; a target or tier set on a
    /// slice of a plan is the planner's; any other target, assignment or tier on the mission or its voyage is a person's;
    /// everything else (the employee's routing, the pipeline stage, the server's routing) is the default.
    /// </summary>
    public static class RoutingChoice
    {
        /// <summary>
        /// Who chose.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="routing">Its resolved routing, or null when none was resolved.</param>
        /// <param name="slice">The slice it runs, or null. Its record of who chose decides while the mission still has the slice's captain and tier.</param>
        /// <returns>The chooser.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static RoutingChooserEnum Of(Mission mission, CaptainRoutingResolution? routing, SliceFitFacts? slice = null)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (mission.TierUpCount > 0) return RoutingChooserEnum.Ladder;
            CaptainTargetSourceEnum? source = routing?.Target != null ? routing.TargetSource : null;
            if (source == CaptainTargetSourceEnum.Executive) return RoutingChooserEnum.Executive;
            bool named = source == CaptainTargetSourceEnum.Mission || source == CaptainTargetSourceEnum.Voyage || mission.Tier.HasValue;
            if (!named) return RoutingChooserEnum.Default;
            if (slice?.ChosenBy != null && slice.Tier == mission.Tier && String.Equals(slice.CaptainTarget?.Describe(), mission.CaptainTarget?.Describe(), StringComparison.Ordinal))
            {
                switch (slice.ChosenBy.Value)
                {
                    case SliceChoiceSourceEnum.Planner: return RoutingChooserEnum.Planner;
                    case SliceChoiceSourceEnum.Executive: return RoutingChooserEnum.Executive;
                    case SliceChoiceSourceEnum.Person: return RoutingChooserEnum.Person;
                    default: return RoutingChooserEnum.Default;
                }
            }

            if (!String.IsNullOrEmpty(mission.RequestedByEmployeeId)) return RoutingChooserEnum.Executive;
            if (!String.IsNullOrEmpty(mission.ArchitectSourceMissionId)) return RoutingChooserEnum.Planner;
            return RoutingChooserEnum.Person;
        }
    }
}
