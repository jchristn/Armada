namespace Armada.Core.Services.Routing
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One mission a dispatch is about to create, as <see cref="DispatchRouter"/> reads it.
    /// </summary>
    public class DispatchRoutingRequest
    {
        /// <summary>
        /// Tenant of the work.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person the work belongs to.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Employee that dispatches, or null when a person does.
        /// </summary>
        public string? DispatchingEmployeeId { get; set; } = null;

        /// <summary>
        /// Mission title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Mission brief.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Mission mode.
        /// </summary>
        public MissionModeEnum Mode { get; set; } = MissionModeEnum.Implementation;

        /// <summary>
        /// Files the mission may change, or null.
        /// </summary>
        public IReadOnlyCollection<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Workspace the mission asks for.
        /// </summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        /// <summary>
        /// Employee somebody named, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty somebody named, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Employee somebody named to verify the work, or null.
        /// </summary>
        public string? Verifier { get; set; } = null;

        /// <summary>
        /// The pipeline that would run, named or by default, or null for one Build stage.
        /// </summary>
        public Pipeline? Pipeline { get; set; } = null;

        /// <summary>
        /// Whether somebody named the pipeline. One that comes from the vessel or the fleet is not named.
        /// </summary>
        public bool PipelineNamed { get; set; } = false;

        /// <summary>
        /// Whether a review stage can follow the mission.
        /// </summary>
        public bool CanBeReviewed { get; set; } = true;
    }
}
