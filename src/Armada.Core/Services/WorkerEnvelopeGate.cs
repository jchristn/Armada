namespace Armada.Core.Services
{
    using System.Collections.Concurrent;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Envelope state for one dispatch decision: the effective envelope, why each visible captain is excluded, the
    /// idle pool routing drew from, and the tier-up baseline.
    /// </summary>
    internal sealed class WorkerEnvelopeGate
    {
        public WorkerEnvelope Envelope { get; set; } = new WorkerEnvelope();
        public Dictionary<string, string> Exclusions { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public List<Captain> Visible { get; set; } = new List<Captain>();
        public List<Captain> IdlePool { get; set; } = new List<Captain>();
        public bool Pinned { get; set; } = false;
        public CaptainTierEnum? BaselineTier { get; set; } = null;

        /// <summary>
        /// Highest tier among the envelope-compatible captains normal routing prefers (the requested captain, or the
        /// employee's prioritized captains), whatever their state. Null when routing names no such captain.
        /// </summary>
        public CaptainTierEnum? ComputeBaselineTier(Mission mission, Employee? employee)
        {
            IEnumerable<Captain> preferred = Visible.Where(c => !Exclusions.ContainsKey(c.Id) && MayRunWorker(c));
            if (!String.IsNullOrEmpty(mission.RequestedCaptainId))
                preferred = preferred.Where(c => c.Id == mission.RequestedCaptainId);
            else if (employee != null && employee.CaptainPriorities.Count > 0)
                preferred = preferred.Where(c => employee.CaptainPriorities.Any(p => EmployeeCaptainPrioritySelector.Matches(p, c)));
            else
                return null;
            List<Captain> list = preferred.ToList();
            if (list.Count == 0) return null;
            return list.Max(CaptainTierSelector.EffectiveTier);
        }

        /// <summary>
        /// Whether tier-up may pick this captain: it meets the envelope, may run the Worker employee, meets the
        /// mission's tier floor and is stronger than the baseline. Never for a pinned (strict or tiered up) mission.
        /// </summary>
        public bool CanTierUpTo(Captain captain, Mission mission)
        {
            if (!captain.Active || Pinned) return false;
            if (Exclusions.ContainsKey(captain.Id)) return false;
            if (!MayRunWorker(captain)) return false;
            if (mission.Tier.HasValue && !CaptainTierSelector.CanHandle(captain, mission.Tier.Value)) return false;
            return !BaselineTier.HasValue || CaptainTierSelector.EffectiveTier(captain) > BaselineTier.Value;
        }

        /// <summary>
        /// The tier-up captain: the lowest-tier idle captain tier-up may pick (so the strongest captains are kept
        /// for work that needs them). Null when there is none.
        /// </summary>
        public Captain? SelectTierUp(Mission mission)
        {
            List<Captain> candidates = IdlePool.Where(c => CanTierUpTo(c, mission)).ToList();
            if (candidates.Count == 0) return null;
            return candidates
                .OrderBy(CaptainTierSelector.EffectiveTier)
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Id, StringComparer.Ordinal)
                .First();
        }

        /// <summary>
        /// Whether any visible captain, in any state, meets the envelope and may run the Worker employee.
        /// </summary>
        public bool AnyCompatibleCaptain()
        {
            return Visible.Any(c => !Exclusions.ContainsKey(c.Id) && MayRunWorker(c));
        }

        private static bool MayRunWorker(Captain captain)
        {
            return captain.Active && DutyResolver.Allows(captain, DutyEnum.Build);
        }
    }
}
