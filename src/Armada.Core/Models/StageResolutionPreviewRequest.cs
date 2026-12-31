namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Whose dispatch to preview the stages of a pipeline for.
    /// </summary>
    public class StageResolutionPreviewRequest
    {
        /// <summary>
        /// Employee (id or name) that would dispatch, such as an executive, or null for a person. A run of an employee
        /// previews its own dispatch when it names none.
        /// </summary>
        public string? DispatchingEmployee { get; set; } = null;

        /// <summary>
        /// Employee (id or name) the mission would name, or null. The stages of a pipeline of several stages decide their own employees.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the mission would name, or null. The stages of a pipeline of several stages have their own duties.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Title of the mission to dispatch. With it or Description, the preview also says whether the dispatch would send the work to
        /// somebody else.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Brief of the mission to dispatch, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Mode of the mission to dispatch.
        /// </summary>
        public MissionModeEnum Mode { get; set; } = MissionModeEnum.Implementation;

        /// <summary>
        /// Files the mission may change, or null.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Workspace the mission to dispatch asks for.
        /// </summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        /// <summary>
        /// True when the dispatch would not name the pipeline, because it is the default of the vessel or the fleet. Such a pipeline is
        /// skipped when Employee or Duty is set.
        /// </summary>
        public bool PipelineIsDefault { get; set; } = false;
    }
}
