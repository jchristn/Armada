namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>Scheduling metadata only: never loads mission outputs, diffs or evidence.</summary>
    public sealed class MissionAdmissionSnapshot
    {
        /// <summary>Mission identifier.</summary>
        public string Id { get; set; } = "";
        /// <summary>Voyage identifier, if any.</summary>
        public string? VoyageId { get; set; }
        /// <summary>Preceding standalone pipeline stage, if any.</summary>
        public string? DependsOnMissionId { get; set; }
        /// <summary>Mission state.</summary>
        public MissionStatusEnum Status { get; set; }
        /// <summary>Current parent voyage state, if a parent exists.</summary>
        public VoyageStatusEnum? VoyageStatus { get; set; }
        /// <summary>Parent mission (a child slice's parent slice), if any.</summary>
        public string? ParentMissionId { get; set; }
        /// <summary>Architect whose plan created this slice, if it is a slice root (R17-5.11).</summary>
        public string? ArchitectSourceMissionId { get; set; }
        /// <summary>Index of this slice in its Architect's plan, if it is a slice root.</summary>
        public int? ArchitectPlanIndex { get; set; }
        /// <summary>Stored owned paths (JSON list), if any.</summary>
        public string? OwnedPathsJson { get; set; }
        /// <summary>Stored read paths (JSON list), if any.</summary>
        public string? ReadsPathsJson { get; set; }
        /// <summary>Whether the mission has ever started.</summary>
        public bool Started { get; set; }

        /// <summary>Project an in-memory mission without carrying its artifacts into admission.</summary>
        public static MissionAdmissionSnapshot FromMission(Mission mission) => new MissionAdmissionSnapshot
        {
            Id = mission.Id, VoyageId = mission.VoyageId, DependsOnMissionId = mission.DependsOnMissionId, Status = mission.Status,
            ParentMissionId = mission.ParentMissionId, ArchitectSourceMissionId = mission.ArchitectSourceMissionId,
            ArchitectPlanIndex = mission.ArchitectPlanIndex, OwnedPathsJson = mission.OwnedPathsJson, ReadsPathsJson = mission.ReadsPathsJson,
            Started = mission.StartedUtc.HasValue
        };
    }
}
