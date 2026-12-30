namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One logical mission of a <see cref="VoyageFlow"/>: its first stage, the stages after it, and every rework and rescue.
    /// </summary>
    public class VoyageFlowMission
    {
        #region Public-Members

        /// <summary>The first stage, which stands for the whole mission (msn_ prefix).</summary>
        public string MissionId { get; set; } = "";

        /// <summary>Title without the employee ending.</summary>
        public string Title { get; set; } = "";

        /// <summary>Vessel, or null for work without a repository.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>The mission this one was filed under, any stage of it, or null. This one starts after its last stage.</summary>
        public string? ParentMissionId { get; set; } = null;

        /// <summary>Whether the mission starts from its parent's branch or from a new one.</summary>
        public MissionBranchStrategyEnum BranchStrategy { get; set; } = MissionBranchStrategyEnum.New;

        /// <summary>An integration mission: it starts after every other mission of the voyage.</summary>
        public bool WaitForVoyageWorkers { get; set; } = false;

        /// <summary>The stages in the order they follow each other, then the rescues, oldest first.</summary>
        [CollectionBound(VoyageFlowLimits.MaxStages)]
        public List<MissionFlowStage> Stages { get; set; } = new List<MissionFlowStage>();

        #endregion
    }
}
