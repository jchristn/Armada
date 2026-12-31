namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/vessels/{id}/overlap-preview and the arguments of preview_mission_overlap: the mission a
    /// caller is about to dispatch.
    /// </summary>
    public class MissionOverlapPreviewRequest
    {
        #region Public-Members

        /// <summary>
        /// Mission title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Mission brief (scoped-files directives and paths in it are read).
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// The dependency the caller already set, or null; the preview suggests none when it is set.
        /// </summary>
        public string? DependsOnMissionId { get; set; } = null;

        /// <summary>
        /// An active mission to leave out of the comparison (the mission itself when re-checking it), or null.
        /// </summary>
        public string? ExcludeMissionId { get; set; } = null;

        /// <summary>
        /// Mode the mission would have.
        /// </summary>
        public MissionModeEnum Mode { get; set; } = MissionModeEnum.Implementation;

        /// <summary>
        /// Files the mission may change, or null.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Employee (id or name) the dispatch would name, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the dispatch would name, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Pipeline (id or name) the dispatch would name, or null for the default of the vessel.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// True for a mission created on its own, which runs in no pipeline.
        /// </summary>
        public bool Standalone { get; set; } = false;

        /// <summary>
        /// Workspace the mission would have.
        /// </summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public MissionOverlapPreviewRequest()
        {
        }

        #endregion
    }
}
