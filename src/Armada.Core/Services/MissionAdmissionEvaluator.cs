namespace Armada.Core.Services
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>Shared safety and capacity explanations used by dispatch and waiting diagnostics.</summary>
    public static class MissionAdmissionEvaluator
    {
        /// <summary>Evaluate a pipeline dependency before safety or capacity gates.</summary>
        public static MissionAssignmentBlocker? Dependency(Mission candidate, Mission? dependency, bool handoffPrepared)
        {
            if (String.IsNullOrEmpty(candidate.DependsOnMissionId)) return null;
            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker { DependsOnMissionId = candidate.DependsOnMissionId };
            if (dependency == null)
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.DependencyNotFinished;
                blocker.Summary = "Waiting for mission " + candidate.DependsOnMissionId + ", which no longer exists.";
            }
            else if (dependency.Status != MissionStatusEnum.Complete && dependency.Status != MissionStatusEnum.WorkProduced)
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.DependencyNotFinished;
                blocker.Summary = "Waiting for mission '" + dependency.Title + "' (" + dependency.Status + ") to finish.";
            }
            else if (dependency.Status == MissionStatusEnum.WorkProduced && !handoffPrepared)
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.DependencyHandoffPending;
                blocker.Summary = "Mission '" + dependency.Title + "' finished; Armada is preparing the handoff to this stage.";
            }
            else return null;
            return blocker;
        }

        /// <summary>Evaluate running branch/broad-scope locks in their canonical order.</summary>
        public static MissionAssignmentBlocker? RunningLocks(Mission candidate, Vessel vessel,
            IReadOnlyList<Mission> running, IReadOnlyList<Mission> broad, bool candidateIsBroad, BranchHolder? held = null)
        {
            MissionAssignmentBlocker? result = null;
            IEnumerable<Mission> holders = running;
            if (broad.Count > 0)
            {
                result = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.VesselBroadScopeMissionActive,
                    Summary = "Broad-scope mission '" + broad[0].Title + "' holds vessel " + vessel.Name + " until it finishes." };
                holders = broad;
            }
            else if (candidateIsBroad && running.Count > 0)
                result = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.BroadScopeWaitingForVessel,
                    Summary = "This is a broad-scope mission; it waits until vessel " + vessel.Name + " has no active missions (" + running.Count + " running)." };
            else if (!String.IsNullOrEmpty(candidate.BranchName))
            {
                List<Mission> branch = running.Where(m => String.Equals(m.BranchName, candidate.BranchName, StringComparison.Ordinal)).ToList();
                if (branch.Count > 0)
                {
                    result = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.BranchInUse,
                        Summary = "Branch " + candidate.BranchName + " is in use by '" + branch[0].Title + "'. This mission continues that branch and starts when it finishes." };
                    holders = branch;
                }
            }
            if (result != null)
            {
                result.SetBlockingMissions(holders.Select(m => m.Id));
                foreach (Mission holder in holders.Take(MissionAssignmentBlocker.MaxListed))
                    result.Advice.Add(new AssignmentBlockerAdvice { Text = "Inspect mission " + holder.Id + " (" + holder.Status + ") before starting overlapping work.",
                        Action = AssignmentBlockerActionEnum.OpenMission, TargetType = "mission", TargetId = holder.Id });
            }
            return result ?? (held == null ? null : BranchHeld(held));
        }

        /// <summary>
        /// The wait for a branch that another worktree on the host still has.
        /// </summary>
        /// <param name="held">What has the branch.</param>
        /// <returns>The blocker.</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal static MissionAssignmentBlocker BranchHeld(BranchHolder held)
        {
            if (held == null) throw new ArgumentNullException(nameof(held));
            MissionAssignmentBlocker result = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.BranchHeld };
            Dock? dock = held.Dock;
            bool releasing = dock != null && dock.State == DockStateEnum.Reclaiming;
            string where = held.HarborName == null ? "on the Admiral's host" : "on Harbor " + held.HarborName;
            DateTime since = releasing ? dock!.ReclaimRequestedUtc ?? held.SinceUtc : held.SinceUtc;
            int minutes = Math.Max(0, (int)(DateTime.UtcNow - since).TotalMinutes);
            string age = minutes + (minutes == 1 ? " minute" : " minutes");
            if (dock != null)
            {
                result.Summary = "Branch " + held.BranchName + " is still checked out in dock " + dock.Id
                    + (held.Mission == null ? "" : " of mission " + held.Mission.Id + " '" + held.Mission.Title + "' (" + held.Mission.Status + ")") + " " + where
                    + (releasing ? ", which has been releasing it for " + age : ", which has had it for " + age)
                    + (held.KeptBecause != null ? ". Armada keeps the worktree because " + held.KeptBecause : "")
                    + (releasing && !String.IsNullOrEmpty(dock.ReclaimLastError) ? ". The last attempt to remove the worktree did not succeed" : "")
                    + ". This mission starts when the branch is free.";
                if (held.Mission != null)
                {
                    result.SetBlockingMissions(new[] { held.Mission.Id });
                    result.Advice.Add(new AssignmentBlockerAdvice { Text = "Inspect mission " + held.Mission.Id + " (" + held.Mission.Status + "), whose dock has the branch.",
                        Action = AssignmentBlockerActionEnum.OpenMission, TargetType = "mission", TargetId = held.Mission.Id });
                }

                if (held.KeptBecause != null || releasing && !String.IsNullOrEmpty(dock.ReclaimLastError))
                    result.Advice.Add(new AssignmentBlockerAdvice { Text = "Open dock " + dock.Id + " to see its worktree and why it is not released.", TargetType = "dock", TargetId = dock.Id });
                return result;
            }

            result.Summary = "Branch " + held.BranchName + " is checked out in " + (held.RelativePath == null ? "another worktree " : "the worktree " + held.RelativePath
                + " (relative to the docks folder) ") + where + ". Armada has known this for " + age + " and does not change that worktree. This mission starts when the branch is free.";
            result.Advice.Add(new AssignmentBlockerAdvice { Text = "Switch it to another branch there, or finish the rebase in it." });
            return result;
        }

        /// <summary>Describe a full numeric gate, including a non-preemptive lowered limit.</summary>
        public static MissionAssignmentBlocker Capacity(MissionAssignmentBlockerReasonEnum reason, string name, int running, int limit,
            AssignmentBlockerActionEnum action, string targetType, string? targetId, string setting, int ceiling = Int32.MaxValue)
        {
            string label = setting switch
            {
                "MaxParallelVoyages" => "maximum parallel voyages",
                "MaxParallelMissionsPerVoyage" => "maximum parallel missions per voyage",
                "MaxConcurrency" => "maximum concurrent missions",
                "MaxConcurrentMissions" => "global maximum concurrent missions",
                "InferenceOptions.MaxConcurrentMissions" => "endpoint maximum concurrent missions",
                _ when setting.StartsWith("Agents.", StringComparison.Ordinal) => "runtime maximum concurrent missions",
                _ => setting
            };
            int required = running == Int32.MaxValue ? Int32.MaxValue : running + 1;
            int? suggested = required <= ceiling && required > limit ? required : null;
            MissionAssignmentBlocker result = new MissionAssignmentBlocker { Reason = reason,
                Summary = name + " has " + running + " running / limit " + limit + ". "
                    + (running > limit ? "The limit is below current usage; existing work continues and new missions wait until usage falls below the limit." : "A slot opens when an agent finishes.") };
            result.Advice.Add(new AssignmentBlockerAdvice { Text = suggested.HasValue
                    ? "To admit one more mission now, raise " + label + " from " + limit + " to " + suggested + "."
                    : "Wait for running work to finish; no supported increase to " + label + " admits another mission now.",
                Action = suggested.HasValue ? action : null, TargetType = targetType, TargetId = targetId,
                Setting = setting, CurrentValue = limit, SuggestedValue = suggested });
            return result;
        }
    }
}
