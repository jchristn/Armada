namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Admission for the slices of an Architect's plan (R17-5.11, R17-5.14): a slice starts only when fewer than the
    /// plan's <c>MaxParallelSlices</c> sibling slices are running, and when it is disjoint from every running sibling and
    /// from every earlier unfinished sibling (so overlapping slices run in plan order). A slice is running from its first
    /// stage's start until every stage of its pipeline has produced its work, completed, failed or been cancelled. Only a slice's first stage is
    /// gated; a slice that has started is never held back. Stateless and thread safe.
    /// </summary>
    public static class SliceAdmission
    {
        #region Private-Members

        // WorkProduced is a finished stage: an intermediate stage keeps it after its handoff until the voyage settles, and
        // a last stage keeps it while it lands (landing order and conflicts are the merge queue's and R17-5.13's).
        private static readonly HashSet<MissionStatusEnum> _Finished = new HashSet<MissionStatusEnum>
        {
            MissionStatusEnum.Complete, MissionStatusEnum.WorkProduced, MissionStatusEnum.Failed, MissionStatusEnum.Cancelled, MissionStatusEnum.LandingFailed
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Evaluate a pending mission against its plan's sibling slices.
        /// </summary>
        /// <param name="candidate">The pending mission.</param>
        /// <param name="missions">Admission snapshots of the vessel's missions.</param>
        /// <param name="maxParallelSlices">Most slices of one plan running at once; 0 or less for no limit.</param>
        /// <param name="ignoreCase">Whether paths compare without case on the host.</param>
        /// <returns>A blocker, or null when the mission may start (or is not the first stage of a slice).</returns>
        /// <exception cref="ArgumentNullException">Thrown when candidate or missions is null.</exception>
        public static MissionAssignmentBlocker? Evaluate(Mission candidate, IEnumerable<MissionAdmissionSnapshot> missions, int maxParallelSlices, bool ignoreCase)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            if (missions == null) throw new ArgumentNullException(nameof(missions));
            if (String.IsNullOrEmpty(candidate.ArchitectSourceMissionId) || !candidate.ArchitectPlanIndex.HasValue || candidate.StartedUtc.HasValue) return null;

            List<MissionAdmissionSnapshot> all = missions.ToList();
            List<MissionAdmissionSnapshot> roots = all.Where(m => m.Id != candidate.Id
                    && String.Equals(m.ArchitectSourceMissionId, candidate.ArchitectSourceMissionId, StringComparison.Ordinal)
                    && m.ArchitectPlanIndex.HasValue && m.ArchitectPlanIndex.Value != candidate.ArchitectPlanIndex.Value
                    && m.Status != MissionStatusEnum.Cancelled)
                .ToList();
            if (roots.Count == 0) return null;

            Dictionary<string, MissionAdmissionSnapshot> rootById = roots.ToDictionary(r => r.Id, r => r, StringComparer.Ordinal);
            rootById[candidate.Id] = MissionAdmissionSnapshot.FromMission(candidate);
            SliceFootprint mine = Footprint(rootById[candidate.Id], rootById);

            List<MissionAdmissionSnapshot> running = new List<MissionAdmissionSnapshot>();
            List<MissionAdmissionSnapshot> unfinished = new List<MissionAdmissionSnapshot>();
            Dictionary<string, List<MissionAdmissionSnapshot>> chains = new Dictionary<string, List<MissionAdmissionSnapshot>>(StringComparer.Ordinal);
            foreach (MissionAdmissionSnapshot root in roots)
            {
                List<MissionAdmissionSnapshot> chain = Chain(root, all);
                chains[root.Id] = chain;
                if (chain.All(m => _Finished.Contains(m.Status))) continue;
                unfinished.Add(root);
                if (root.Started || root.Status != MissionStatusEnum.Pending) running.Add(root);
            }

            if (maxParallelSlices > 0 && running.Count >= maxParallelSlices)
            {
                MissionAssignmentBlocker limit = new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.SliceParallelLimit,
                    Summary = "This plan runs " + running.Count + " of " + maxParallelSlices + " slices at once (MaxParallelSlices). Slice "
                        + (candidate.ArchitectPlanIndex.Value + 1) + " starts when one of them finishes."
                };
                limit.SetBlockingMissions(running.SelectMany(r => chains[r.Id]).Where(m => !_Finished.Contains(m.Status)).Select(m => m.Id));
                return limit;
            }

            foreach (MissionAdmissionSnapshot other in unfinished.OrderBy(r => r.ArchitectPlanIndex!.Value))
            {
                bool started = running.Contains(other);
                if (!started && other.ArchitectPlanIndex!.Value > candidate.ArchitectPlanIndex.Value) continue;
                SliceDisjointnessResult check = SliceDisjointness.Check(mine, Footprint(other, rootById), ignoreCase);
                if (check.Disjoint) continue;
                MissionAssignmentBlocker overlap = new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.SliceOverlap,
                    Summary = "Slice " + (candidate.ArchitectPlanIndex.Value + 1) + " waits for slice " + (other.ArchitectPlanIndex!.Value + 1)
                        + " of the same plan to finish: " + Describe(check) + "."
                };
                overlap.SetBlockingMissions(chains[other.Id].Where(m => !_Finished.Contains(m.Status)).Select(m => m.Id));
                return overlap;
            }

            return null;
        }

        #endregion

        #region Private-Methods

        private static SliceFootprint Footprint(MissionAdmissionSnapshot root, Dictionary<string, MissionAdmissionSnapshot> rootById)
        {
            SliceFootprint footprint = new SliceFootprint
            {
                Key = root.Id,
                PlanIndex = root.ArchitectPlanIndex ?? 0,
                OwnedPaths = MissionOwnership.Paths(root.OwnedPathsJson),
                ReadsPaths = MissionOwnership.Paths(root.ReadsPathsJson)
            };
            string? parent = root.ParentMissionId;
            while (!String.IsNullOrEmpty(parent) && footprint.Ancestors.Add(parent!))
                parent = rootById.TryGetValue(parent!, out MissionAdmissionSnapshot? up) ? up.ParentMissionId : null;
            return footprint;
        }

        // The slice's pipeline: its root and every mission that depends on it, stage after stage (rework included).
        private static List<MissionAdmissionSnapshot> Chain(MissionAdmissionSnapshot root, List<MissionAdmissionSnapshot> all)
        {
            List<MissionAdmissionSnapshot> chain = new List<MissionAdmissionSnapshot> { root };
            HashSet<string> members = new HashSet<string>(StringComparer.Ordinal) { root.Id };
            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (MissionAdmissionSnapshot m in all)
                {
                    if (members.Contains(m.Id) || String.IsNullOrEmpty(m.DependsOnMissionId) || !members.Contains(m.DependsOnMissionId!)) continue;
                    members.Add(m.Id);
                    chain.Add(m);
                    grew = true;
                }
            }

            return chain;
        }

        private static string Describe(SliceDisjointnessResult check)
        {
            switch (check.Kind)
            {
                case SliceOverlapKindEnum.Dependency: return "one depends on the other";
                case SliceOverlapKindEnum.EmptyOwnedPaths: return "a slice without owned paths could touch anything, so it never runs beside another";
                case SliceOverlapKindEnum.OwnedPaths: return "both own " + check.Detail;
                case SliceOverlapKindEnum.OwnedRead: return "one owns what the other reads (" + check.Detail + ")";
                default: return "they overlap";
            }
        }

        #endregion
    }
}
