namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Answers "why this employee on this captain" for any mission (explain_assignment, AG-6.5). It reads the mission's latest
    /// selection decision when one was recorded (who chose, the reason code, the fit result, the captains passed over), and
    /// otherwise works out who chose from what the mission carries, the same way the decision would.
    /// </summary>
    public sealed class AssignmentExplainer
    {
        /// <summary>
        /// Most captains passed over that are listed.
        /// </summary>
        public const int MaxPassedOver = 25;

        private readonly DatabaseDriver _Database;
        private readonly ISliceFitSource _SliceFit;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public AssignmentExplainer(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _SliceFit = new PlanSliceFitSource(database);
        }

        /// <summary>
        /// Explain a mission's assignment.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The explanation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller cannot see the mission.</exception>
        public async Task<MissionAssignmentExplanation> ExplainAsync(AuthContext caller, string missionId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(missionId)) throw new ArgumentNullException(nameof(missionId));
            Mission mission = await ReadMissionAsync(caller, missionId.Trim(), token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Mission not found: " + missionId);

            Employee? employee = await new StageEmployeeResolver(_Database).ReadForMissionAsync(mission, token).ConfigureAwait(false);
            MissionAssignmentExplanation answer = new MissionAssignmentExplanation
            {
                MissionId = mission.Id,
                Status = mission.Status,
                EmployeeId = mission.EmployeeId ?? employee?.Id,
                EmployeeName = mission.EmployeeName ?? employee?.Name,
                Duty = DutyResolver.OfOrBuild(mission),
                TierUpCount = mission.TierUpCount,
                TieredUpFromModel = mission.TieredUpFromModel
            };
            answer.EmployeeReason = await EmployeeReasonAsync(mission, employee, token).ConfigureAwait(false);

            CaptainRoutingResolution routing = CaptainTargetResolver.Resolve(mission, null, employee, CaptainSelectionStrategyEnum.MostRemainingAllowance);
            answer.Target = routing.Target?.Copy();
            answer.TargetSource = routing.Target != null ? routing.TargetSource : null;
            SliceFitFacts? slice = await _SliceFit.ReadMissionAsync(mission, token).ConfigureAwait(false);
            answer.Chooser = RoutingChoice.Of(mission, routing, slice);
            answer.FitResult = slice?.FitResult;
            if (slice != null) answer.SizeBand = SizeBands.Of(slice.Files, slice.Steps, slice.ContextTokens);

            CaptainSelectionDecision? decision = String.IsNullOrEmpty(mission.TenantId) ? null
                : await _Database.CaptainSelections.ReadCurrentDecisionAsync(mission.TenantId, mission.Id, null, token).ConfigureAwait(false);
            if (decision != null) await ReadDecisionAsync(answer, decision, token).ConfigureAwait(false);

            string? captainId = mission.CaptainId ?? decision?.SelectedCaptainId;
            Captain? captain = String.IsNullOrEmpty(captainId) ? null : await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain != null)
            {
                answer.CaptainId = captain.Id;
                answer.CaptainName = captain.Name;
                answer.Runtime = captain.Runtime;
                answer.Model = captain.Model;
                answer.LoginId = captain.LoginId;
                answer.Tier ??= CaptainTierSelector.EffectiveTier(captain);
            }

            if (!String.IsNullOrEmpty(answer.EmployeeId) && !String.IsNullOrEmpty(mission.TenantId) && captain != null)
                answer.TrackRecord = (await new FirstPassRateService(_Database).ComputeAsync(mission.TenantId, answer.EmployeeId, token).ConfigureAwait(false))
                    .Where(r => String.Equals(r.CaptainId, captain.Id, StringComparison.Ordinal)).ToList();

            answer.Summary = Summarize(answer, mission, await RequesterNameAsync(mission, token).ConfigureAwait(false));
            return answer;
        }

        internal static string Summarize(MissionAssignmentExplanation answer, Mission mission, string? requester)
        {
            string who = answer.EmployeeName ?? "Nobody";
            if (answer.CaptainId == null)
                return who + " (" + answer.Duty + ") will do this mission. No captain is assigned yet" + (mission.Status == MissionStatusEnum.Pending ? "; see the assignment blocker for why it waits." : ".");
            string on = (answer.CaptainName ?? answer.CaptainId) + " (" + answer.Runtime + (String.IsNullOrEmpty(answer.Model) ? "" : ", " + answer.Model)
                + (answer.Tier.HasValue ? ", " + answer.Tier.Value : "") + ")";
            string why;
            switch (answer.Chooser)
            {
                case RoutingChooserEnum.Ladder:
                    why = "the ladder moved it to a stronger captain after a failure (" + answer.TierUpCount + (answer.TierUpCount == 1 ? " tier-up" : " tier-ups")
                        + (String.IsNullOrEmpty(answer.TieredUpFromModel) ? "" : ", from " + answer.TieredUpFromModel) + ")";
                    break;
                case RoutingChooserEnum.Executive:
                    why = (requester ?? "the employee that dispatched it") + " chose it under its ChooseCaptain authority";
                    break;
                case RoutingChooserEnum.Planner:
                    why = "the plan named it for this slice";
                    break;
                case RoutingChooserEnum.Person:
                    why = "a person named the captain, target or tier";
                    break;
                default:
                    why = "nothing named a captain, so routing chose it" + (String.IsNullOrEmpty(answer.ReasonCode) ? "" : " (" + answer.ReasonCode + ")");
                    break;
            }

            return who + " (" + answer.Duty + ") runs this mission on " + on + " because " + why + "."
                + (answer.FitResult == null ? "" : " Fit check: " + answer.FitResult + ".");
        }

        private async Task ReadDecisionAsync(MissionAssignmentExplanation answer, CaptainSelectionDecision decision, CancellationToken token)
        {
            answer.DecisionId = decision.Id;
            answer.DecidedUtc = decision.EvaluatedUtc;
            answer.ReasonCode = String.IsNullOrEmpty(decision.SelectedRoutingBucket) ? decision.PrimaryReasonCode : decision.SelectedRoutingBucket + " (" + decision.PrimaryReasonCode + ")";
            if (decision.Chooser.HasValue) answer.Chooser = decision.Chooser.Value;
            if (decision.Target != null)
            {
                answer.Target = decision.Target.Copy();
                answer.TargetSource = decision.TargetSource;
            }

            answer.FitResult ??= decision.FitResult;
            answer.SizeBand ??= decision.SizeBand;
            answer.Tier = decision.SelectedTier;
            EnumerationResult<CaptainSelectionCandidateRecord> candidates = await _Database.CaptainSelections.EnumerateCandidatesAsync(decision.TenantId!, decision.Id, null, null,
                new PagedQuery(MaxPassedOver, MaxPassedOver), token).ConfigureAwait(false);
            answer.PassedOver = candidates.Objects.Where(c => !String.Equals(c.CaptainId, decision.SelectedCaptainId, StringComparison.Ordinal))
                .OrderBy(c => c.Rank).Select(c => new AssignmentCandidate
                {
                    CaptainId = c.CaptainId, CaptainName = c.CaptainName, Model = c.ConfiguredModel, Reason = String.IsNullOrEmpty(c.LossReasonCode) ? c.PrimaryReasonCode : c.LossReasonCode, Eligible = c.Eligible
                }).ToList();
        }

        private async Task<string> EmployeeReasonAsync(Mission mission, Employee? employee, CancellationToken token)
        {
            if (employee == null) return "No employee is named, so the work runs as the built-in " + DutyResolver.OfOrBuild(mission) + " duty.";
            if (employee.IsBuiltIn) return employee.Name + " is the built-in employee for the duty " + DutyResolver.OfOrBuild(mission) + ".";
            if (!String.IsNullOrEmpty(mission.RequestedByEmployeeId) && mission.RequestedByEmployeeId != employee.Id && !String.IsNullOrEmpty(mission.TenantId))
            {
                List<Employee> below = await _Database.Employees.EnumerateSubtreeAsync(mission.TenantId, mission.RequestedByEmployeeId, token).ConfigureAwait(false);
                if (below.Any(e => e.Id == employee.Id))
                    return employee.Name + " holds the duty " + DutyResolver.OfOrBuild(mission) + " below the employee that dispatched the work.";
            }

            if (!String.IsNullOrEmpty(mission.ArchitectSourceMissionId)) return employee.Name + " was given this slice when the plan was dispatched.";
            return employee.Name + " was named for the work when it was dispatched.";
        }

        private async Task<string?> RequesterNameAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.RequestedByEmployeeId) || String.IsNullOrEmpty(mission.TenantId)) return null;
            return (await _Database.Employees.ReadAsync(mission.TenantId, mission.RequestedByEmployeeId, token).ConfigureAwait(false))?.Name;
        }

        private async Task<Mission?> ReadMissionAsync(AuthContext caller, string missionId, CancellationToken token)
        {
            if (caller.IsAdmin) return await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(caller.TenantId)) return null;
            if (caller.IsTenantAdmin || String.IsNullOrEmpty(caller.UserId)) return await _Database.Missions.ReadAsync(caller.TenantId, missionId, token).ConfigureAwait(false);
            return await _Database.Missions.ReadAsync(caller.TenantId, caller.UserId, missionId, token).ConfigureAwait(false);
        }
    }
}
