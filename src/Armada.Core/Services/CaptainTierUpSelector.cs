namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>Chooses a different, visible captain for a bounded recovery attempt without requiring a planning stage.</summary>
    public static class CaptainTierUpSelector
    {
        /// <summary>
        /// Choose the captain for one tier-up hop (see <see cref="ChooseAsync"/>).
        /// </summary>
        /// <exception cref="ArgumentNullException">Database, mission or voyage missions is null.</exception>
        public static async Task<Captain?> SelectAsync(DatabaseDriver database, Mission mission, string? failedCaptainId,
            IReadOnlyList<Mission> voyageMissions, CancellationToken token = default)
        {
            return (await ChooseAsync(database, mission, failedCaptainId, voyageMissions, token).ConfigureAwait(false))?.Captain;
        }

        /// <summary>
        /// Choose the captain for one tier-up hop (RS-5.6). When the mission's employee (the Worker employee when the
        /// stage has none) has a tier-up ladder, the hop goes to the first eligible captain on a rung above the
        /// failed captain's rung (rung 0 when it matches none), an idle one before a busy one; past the top rung there is
        /// no tier-up. With no ladder the hop must reach a captain with a strictly higher effective tier than the
        /// failed captain: the voyage's planner, then an available alternative from Worker priorities, then its
        /// reviewer, then another eligible worker. Ownership, employee restrictions, quarantine and minimum tier apply.
        /// A reviewer chosen as worker must be excluded from the following review. Null means no captain qualifies.
        /// </summary>
        /// <exception cref="ArgumentNullException">Database, mission or voyage missions is null.</exception>
        public static async Task<TierUpChoice?> ChooseAsync(DatabaseDriver database, Mission mission, string? failedCaptainId,
            IReadOnlyList<Mission> voyageMissions, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(voyageMissions);
            List<Captain> captains = await database.Captains.EnumerateAsync(token).ConfigureAwait(false);
            await CaptainProfileTiers.ApplyAsync(database, captains, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(mission.AllowedCaptainSetId))
            {
                // The ladder never carries work to a captain that whoever dispatched it was not given.
                List<string> allowed = await database.DispatchTerms.ReadSetAsync(mission.AllowedCaptainSetId, token).ConfigureAwait(false);
                captains = captains.Where(c => c.Id == failedCaptainId || allowed.Contains(c.Id)).ToList();
            }
            Captain? failed = failedCaptainId == null ? null : captains.FirstOrDefault(c => c.Id == failedCaptainId);
            List<Captain> eligible = captains.Where(c => c.Active && c.Id != failedCaptainId && c.TenantId == mission.TenantId
                && (c.UserId == null || c.UserId == mission.UserId)
                && (c.State == CaptainStateEnum.Idle || c.State == CaptainStateEnum.Working)
                && (!c.QuarantineUntilUtc.HasValue || c.QuarantineUntilUtc <= DateTime.UtcNow)
                && (!mission.Tier.HasValue || CaptainTierSelector.CanHandle(c, mission.Tier.Value))
                && DutyResolver.Allows(c, DutyEnum.Build)).ToList();
            eligible = await MeetingWorkerEnvelopeAsync(database, mission, eligible, token).ConfigureAwait(false);
            StageEmployeeResolver resolver = new StageEmployeeResolver(database);
            Employee? worker = Working(await EmployeeScopeLookup.ReadBuiltInAsync(database, mission.TenantId, DutyEnum.Build, token).ConfigureAwait(false));
            Employee? stage = Working(await resolver.ReadForMissionAsync(mission, token).ConfigureAwait(false)) ?? worker;
            if (stage != null && stage.Ladder.Count > 0) return OnLadder(stage.Ladder, failed, eligible);
            Employee? reviewer = Working(await EmployeeScopeLookup.ReadBuiltInAsync(database, mission.TenantId, DutyEnum.Judge, token).ConfigureAwait(false));

            // No ladder: only a strictly stronger captain is a tier-up (G12), which also rules out going in circles.
            if (failed != null)
            {
                CaptainTierEnum failedTier = CaptainTierSelector.EffectiveTier(failed);
                eligible = eligible.Where(c => CaptainTierSelector.EffectiveTier(c) > failedTier).ToList();
            }
            Captain? chosen = ByRole(eligible, reviewer, worker, voyageMissions);
            return chosen == null ? null : new TierUpChoice(chosen, null, 0);
        }

        private static TierUpChoice? OnLadder(List<EmployeeCaptainPriority> ladder, Captain? failed, List<Captain> eligible)
        {
            int failedRung = failed == null ? -1 : ladder.FindIndex(rung => EmployeeCaptainPrioritySelector.Matches(rung, failed));
            for (int rung = Math.Max(failedRung + 1, 0); rung < ladder.Count; rung++)
            {
                Captain? chosen = eligible.Where(c => EmployeeCaptainPrioritySelector.Matches(ladder[rung], c))
                    .OrderBy(c => c.State == CaptainStateEnum.Idle ? 0 : 1).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
                if (chosen != null) return new TierUpChoice(chosen, rung, ladder.Count);
            }
            return null;
        }

        private static Employee? Working(Employee? employee)
        {
            return employee?.Status == EmployeeStatusEnum.Active ? employee : null;
        }

        private static Captain? ByRole(List<Captain> eligible, Employee? reviewer, Employee? worker, IReadOnlyList<Mission> voyageMissions)
        {
            foreach (DutyEnum duty in new[] { DutyEnum.Plan, DutyEnum.Specify })
            {
                foreach (Mission planner in voyageMissions.Where(m => DutyResolver.Of(m) == duty))
                {
                    Captain? candidate = eligible.FirstOrDefault(c => c.Id == planner.CaptainId);
                    if (candidate != null) return candidate;
                }
            }
            List<Captain> idle = eligible.Where(c => c.State == CaptainStateEnum.Idle).ToList();
            if (worker != null)
            {
                Captain? priority = EmployeeCaptainPrioritySelector.Select(worker, idle);
                if (priority != null) return priority;
                if (worker.CaptainPriorities.Count == 0)
                {
                    Captain? preferred = idle.FirstOrDefault(c => c.Id == worker.DefaultCaptainId);
                    if (preferred != null) return preferred;
                }
            }
            // A Worker > Judge voyage has no planner. Its reviewer is a known alternative, not a model-name guess.
            foreach (Mission review in voyageMissions.Where(m => DutyResolver.Of(m) == DutyEnum.Judge).OrderByDescending(m => m.CreatedUtc))
            {
                Captain? candidate = eligible.FirstOrDefault(c => c.Id == (review.CaptainId ?? review.RequestedCaptainId));
                if (candidate != null) return candidate;
                if (reviewer != null)
                {
                    candidate = EmployeeCaptainPrioritySelector.Select(reviewer, idle);
                    if (candidate == null && reviewer.CaptainPriorities.Count == 0) candidate = idle.FirstOrDefault(c => c.Id == reviewer.DefaultCaptainId);
                    if (candidate != null) return candidate;
                }
            }
            if (worker != null && !EmployeeCaptainPrioritySelector.AllowsGeneralFallback(worker)) return null;
            return idle.OrderByDescending(CaptainTierSelector.EffectiveTier).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
        }

        // A recovery captain must meet the Worker eligibility envelope too, or the pinned rework could never start.
        private static async Task<List<Captain>> MeetingWorkerEnvelopeAsync(DatabaseDriver database, Mission mission, List<Captain> captains, CancellationToken token)
        {
            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            WorkerEnvelope? envelope = WorkerEnvelopeRules.Effective(vessel?.WorkerEnvelope, mission.WorkerEnvelope);
            if (!WorkerEnvelopeRules.ConstrainsCaptains(envelope)) return captains;
            // One read for every linked profile instead of one per captain (RS-10.3).
            Dictionary<string, ModelProfile> profiles = await database.ModelProfiles.ReadManyAsync(captains.Select(c => c.ModelProfileId), token).ConfigureAwait(false);
            List<Captain> meeting = new List<Captain>();
            foreach (Captain captain in captains)
            {
                ModelProfile? profile = null;
                if (!String.IsNullOrEmpty(captain.ModelProfileId)) profiles.TryGetValue(captain.ModelProfileId, out profile);
                if (WorkerEnvelopeRules.IneligibilityReason(envelope, captain, profile) == null) meeting.Add(captain);
            }
            return meeting;
        }
    }
}
