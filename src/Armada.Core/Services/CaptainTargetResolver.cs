namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The one place that turns a captain target into a candidate set and resolves which target and strategy route a
    /// mission. Precedence (docs/CAPTAIN_ROUTING.md): the mission's own target (or requested captain), then the voyage
    /// assignment for the mission's employee, then the pipeline stage's target, then the employee's captain priorities,
    /// then the employee's default captain, then the general buckets. A strategy comes from the first of those layers that
    /// sets one, then the employee's selection strategy, then the server setting. Stateless and thread safe.
    /// </summary>
    public static class CaptainTargetResolver
    {
        /// <summary>
        /// Whether a captain matches a target. Captain targets match the captain id; Login targets match
        /// <see cref="Captain.LoginId"/>; Runtime targets match the runtime and, when set, the model (case-insensitive).
        /// Does not check availability, scope or eligibility.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="captain">Captain.</param>
        /// <returns>True when the captain matches.</returns>
        /// <exception cref="ArgumentNullException">The target or captain is null.</exception>
        public static bool Matches(CaptainTarget target, Captain captain)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            return MismatchReason(target, captain) == null;
        }

        /// <summary>
        /// Why a captain does not match a target: <see cref="UsageSelectionReasonCodes.LoginMismatch"/> for a Login
        /// target, <see cref="UsageSelectionReasonCodes.TargetMismatch"/> otherwise; null when it matches.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="captain">Captain.</param>
        /// <returns>The reason code, or null.</returns>
        /// <exception cref="ArgumentNullException">The target or captain is null.</exception>
        public static string? MismatchReason(CaptainTarget target, Captain captain)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            switch (target.Kind)
            {
                case CaptainTargetKindEnum.Captain:
                    return String.Equals(target.CaptainId, captain.Id, StringComparison.Ordinal) ? null : UsageSelectionReasonCodes.TargetMismatch;
                case CaptainTargetKindEnum.Login:
                    return target.LoginId != null && String.Equals(target.LoginId, captain.LoginId, StringComparison.Ordinal) ? null : UsageSelectionReasonCodes.LoginMismatch;
                case CaptainTargetKindEnum.Runtime:
                    if (target.Runtime == null || captain.Runtime != target.Runtime.Value) return UsageSelectionReasonCodes.TargetMismatch;
                    if (target.Model != null && !String.Equals(target.Model, captain.Model?.Trim(), StringComparison.OrdinalIgnoreCase)) return UsageSelectionReasonCodes.TargetMismatch;
                    return null;
                default:
                    return UsageSelectionReasonCodes.TargetMismatch;
            }
        }

        /// <summary>
        /// The captains a target asks for, in the order given. Does not check availability, scope or eligibility.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="captains">Captains to filter.</param>
        /// <returns>The matching captains.</returns>
        /// <exception cref="ArgumentNullException">The target or captain list is null.</exception>
        public static List<Captain> Candidates(CaptainTarget target, IEnumerable<Captain> captains)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            return captains.Where(c => c != null && MismatchReason(target, c) == null).ToList();
        }

        /// <summary>
        /// The voyage assignment that applies to an employee: an exact employee match wins; a wildcard ("*" or empty)
        /// assignment is the fallback. Null when none applies.
        /// </summary>
        /// <param name="assignments">The voyage's assignments.</param>
        /// <param name="routingEmployeeName">The mission's routing employee.</param>
        /// <param name="employeeId">Identifier of that employee, or null. It matches after a rename too.</param>
        /// <returns>The assignment, or null.</returns>
        /// <exception cref="ArgumentNullException">The assignment list is null.</exception>
        public static CaptainAssignmentOverride? ChooseAssignment(IReadOnlyList<CaptainAssignmentOverride> assignments, string routingEmployeeName, string? employeeId = null)
        {
            if (assignments == null) throw new ArgumentNullException(nameof(assignments));
            CaptainAssignmentOverride? wildcard = null;
            foreach (CaptainAssignmentOverride assignment in assignments)
            {
                if (assignment == null) continue;
                if (String.IsNullOrEmpty(assignment.EmployeeName) || assignment.EmployeeName == "*")
                {
                    wildcard ??= assignment;
                    continue;
                }
                if (employeeId != null && assignment.EmployeeId == employeeId) return assignment;
                if (LegacyPersonaDuties.Matches(assignment.EmployeeName, routingEmployeeName)) return assignment;
            }
            return wildcard;
        }

        /// <summary>
        /// Resolve the target and strategy that route a mission, in the documented precedence order.
        /// </summary>
        /// <param name="mission">Mission (its <see cref="Mission.CaptainTarget"/>, source and requested captain).</param>
        /// <param name="assignment">The voyage assignment for the mission's employee, or null.</param>
        /// <param name="employee">The mission's routing employee definition, or null.</param>
        /// <param name="serverStrategy">The server-wide usage selection strategy.</param>
        /// <returns>The resolution.</returns>
        /// <exception cref="ArgumentNullException">The mission is null.</exception>
        public static CaptainRoutingResolution Resolve(Mission mission, CaptainAssignmentOverride? assignment, Employee? employee, CaptainSelectionStrategyEnum serverStrategy)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            CaptainRoutingResolution resolution = new CaptainRoutingResolution();
            CaptainTarget? missionTarget = MissionTarget(mission);
            CaptainTarget? stageTarget = StageTarget(mission);
            CaptainTarget? voyageTarget = assignment?.ToTarget();
            string? requested = String.IsNullOrEmpty(mission.RequestedCaptainId) ? null : mission.RequestedCaptainId;

            if (requested != null && (missionTarget == null || missionTarget.Kind == CaptainTargetKindEnum.Captain || mission.TierUpCount > 0))
            {
                // A requested captain (from the dispatch, a voyage captain assignment, or a tier-up) routes first.
                bool fromVoyage = missionTarget == null && assignment != null && String.Equals(assignment.CaptainId, requested, StringComparison.Ordinal);
                resolution.Target = missionTarget != null && missionTarget.Kind == CaptainTargetKindEnum.Captain && String.Equals(missionTarget.CaptainId, requested, StringComparison.Ordinal)
                    ? missionTarget.Copy()
                    : new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = requested, Strict = fromVoyage && assignment!.StrictCaptain };
                resolution.TargetSource = fromVoyage ? CaptainTargetSourceEnum.Voyage : CaptainTargetSourceEnum.Mission;
            }
            else if (missionTarget != null)
            {
                resolution.Target = missionTarget.Copy();
                resolution.TargetSource = CaptainTargetSourceEnum.Mission;
            }
            else if (voyageTarget != null)
            {
                resolution.Target = voyageTarget;
                resolution.TargetSource = CaptainTargetSourceEnum.Voyage;
            }
            else if (stageTarget != null)
            {
                resolution.Target = stageTarget.Copy();
                resolution.TargetSource = CaptainTargetSourceEnum.Stage;
            }
            else if (employee != null && (employee.CaptainPriorities.Count > 0 || !String.IsNullOrEmpty(employee.DefaultCaptainId)))
            {
                resolution.TargetSource = CaptainTargetSourceEnum.Employee;
                if (employee.CaptainPriorities.Count == 0)
                    resolution.Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = employee.DefaultCaptainId };
            }

            // What an employee chose when it dispatched the work is told apart from what a person chose.
            if (mission.RequestedByEmployeeId != null && mission.TierUpCount == 0 && (resolution.TargetSource == CaptainTargetSourceEnum.Mission || resolution.TargetSource == CaptainTargetSourceEnum.Voyage))
                resolution.TargetSource = CaptainTargetSourceEnum.Executive;

            // The strategy comes from the first layer that sets one, in the same precedence order.
            if (missionTarget?.Strategy != null) SetStrategy(resolution, missionTarget.Strategy.Value, CaptainTargetSourceEnum.Mission);
            else if (assignment?.Strategy != null) SetStrategy(resolution, assignment.Strategy.Value, CaptainTargetSourceEnum.Voyage);
            else if (stageTarget?.Strategy != null) SetStrategy(resolution, stageTarget.Strategy.Value, CaptainTargetSourceEnum.Stage);
            else if (employee?.SelectionStrategy != null) SetStrategy(resolution, employee.SelectionStrategy.Value, CaptainTargetSourceEnum.Employee);
            else SetStrategy(resolution, serverStrategy, CaptainTargetSourceEnum.Server);
            return resolution;
        }

        /// <summary>
        /// Apply the legacy equivalence to a mission about to be created: a target is validated, a Captain target sets
        /// <see cref="Mission.RequestedCaptainId"/>, and a Login or Runtime target clears it (the target wins when both
        /// are sent). A mission with no target is unchanged. Sets <see cref="Mission.CaptainTargetSource"/> to Mission
        /// when unset.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>A note when the target replaced a different requested captain, otherwise null.</returns>
        /// <exception cref="ArgumentNullException">The mission is null.</exception>
        /// <exception cref="ArgumentException">The target is invalid.</exception>
        public static string? Normalize(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (mission.CaptainTarget == null)
            {
                mission.CaptainTargetSource = null;
                return null;
            }
            mission.CaptainTarget.Validate();
            mission.CaptainTargetSource ??= CaptainTargetSourceEnum.Mission;
            if (mission.CaptainTargetSource != CaptainTargetSourceEnum.Mission) return null;
            string? previous = String.IsNullOrEmpty(mission.RequestedCaptainId) ? null : mission.RequestedCaptainId;
            string? next = mission.CaptainTarget.Kind == CaptainTargetKindEnum.Captain ? mission.CaptainTarget.CaptainId : null;
            mission.RequestedCaptainId = next;
            if (previous != null && !String.Equals(previous, next, StringComparison.Ordinal))
                return "CaptainTarget (" + mission.CaptainTarget.Describe() + ") wins over RequestedCaptainId " + previous + ".";
            return null;
        }

        /// <summary>
        /// The identity captains are grouped by for per-login usage ranking: the captain's runtime login, else the usage
        /// account it reports (host default login), else the captain itself.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="accountKey">The captain's usage account key, or null.</param>
        /// <returns>The grouping key.</returns>
        /// <exception cref="ArgumentNullException">The captain is null.</exception>
        public static string LoginKey(Captain captain, string? accountKey)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (!String.IsNullOrEmpty(captain.LoginId)) return "login:" + captain.LoginId;
            if (!String.IsNullOrEmpty(accountKey)) return "account:" + accountKey;
            return "captain:" + captain.Id;
        }

        /// <summary>The mission's own (dispatch) target, or null.</summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The target, or null.</returns>
        /// <exception cref="ArgumentNullException">The mission is null.</exception>
        public static CaptainTarget? MissionTarget(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            return mission.CaptainTarget != null && (mission.CaptainTargetSource ?? CaptainTargetSourceEnum.Mission) == CaptainTargetSourceEnum.Mission ? mission.CaptainTarget : null;
        }

        /// <summary>The pipeline stage target copied onto the mission, or null.</summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The target, or null.</returns>
        /// <exception cref="ArgumentNullException">The mission is null.</exception>
        public static CaptainTarget? StageTarget(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            return mission.CaptainTarget != null && mission.CaptainTargetSource == CaptainTargetSourceEnum.Stage ? mission.CaptainTarget : null;
        }

        private static void SetStrategy(CaptainRoutingResolution resolution, CaptainSelectionStrategyEnum strategy, CaptainTargetSourceEnum source)
        {
            resolution.Strategy = strategy;
            resolution.StrategySource = source;
        }
    }
}
