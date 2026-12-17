namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>Opt-in pause after a silent Codex process has actually stopped. Preserve its exact dock.</summary>
    internal static class CodexIdleHold
    {
        internal const string Prefix = "Codex idle hold. ";

        internal static int Minutes(Mission? mission, Captain captain, string? vessel, string? minutes)
        {
            if (mission == null || String.IsNullOrWhiteSpace(vessel) || mission.VesselId != vessel
                || mission.Status != MissionStatusEnum.InProgress || mission.CaptainId != captain.Id
                || captain.Runtime != AgentRuntimeEnum.Codex || !mission.ProcessId.HasValue
                || !mission.StartedUtc.HasValue || !mission.LastHeartbeatUtc.HasValue
                || mission.LastHeartbeatUtc.Value < mission.StartedUtc.Value
                || String.IsNullOrEmpty(mission.DockId) || String.IsNullOrEmpty(mission.BranchName)
                || !mission.BranchName.StartsWith("armada/", StringComparison.Ordinal)
                || !mission.BranchName.EndsWith("/" + mission.Id, StringComparison.Ordinal))
                return 0;
            return Int32.TryParse(minutes, out int value) && value >= 15 && value <= 1440 ? value : 0;
        }

        internal static bool HasCheckpoint(Mission mission) =>
            mission.FailureKind == MissionFailureKindEnum.StallRecoveryExhausted
            && mission.FailureReason?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && !String.IsNullOrEmpty(mission.DockId) && !String.IsNullOrEmpty(mission.BranchName);

        internal static bool SameDock(Mission mission, Dock? dock, string captainId, string? harborId) =>
            dock != null && dock.Active && dock.Id == mission.DockId && dock.CaptainId == captainId
            && dock.TenantId == mission.TenantId && dock.UserId == mission.UserId && dock.VesselId == mission.VesselId
            && dock.BranchName == mission.BranchName && dock.HarborId == harborId && !String.IsNullOrEmpty(dock.WorktreePath);

        internal static void PrepareResume(Mission mission)
        {
            if (String.IsNullOrEmpty(mission.CaptainId))
                throw new InvalidOperationException("The checkpoint has no owning captain.");
            mission.RequestedCaptainId = mission.CaptainId;
            mission.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = mission.CaptainId, Strict = true };
            mission.CaptainTargetSource = CaptainTargetSourceEnum.Mission;
            mission.LastHeartbeatUtc = null;
            mission.FirstOutputUtc = null;
        }
    }
}
