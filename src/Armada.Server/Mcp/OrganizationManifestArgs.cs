namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of the organization manifest, advice and stage resolution tools.
    /// </summary>
    public class OrganizationManifestArgs : PagingArgs
    {
        /// <summary>
        /// Manifest text (YAML).
        /// </summary>
        public string? Manifest { get; set; } = null;

        /// <summary>
        /// Why; recorded on the apply and on every revision it writes.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Grant the authority the manifest asks for (a signed-in person with an elevation).
        /// </summary>
        public bool GrantAuthority { get; set; } = false;

        /// <summary>
        /// Apply only these employees of the manifest.
        /// </summary>
        public List<string>? Only { get; set; } = null;

        /// <summary>
        /// Manifest apply id (mfa_ prefix).
        /// </summary>
        public string? ApplyId { get; set; } = null;

        /// <summary>
        /// Employee id or name: the top of the subtree to export or advise on, or the employee to assign in a stage preview.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Name written in the exported manifest.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Advice kind filter.
        /// </summary>
        public OrganizationAdviceKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Pipeline name or id.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// Employee whose dispatch the stage preview pretends to be.
        /// </summary>
        public string? DispatchingEmployee { get; set; } = null;

        /// <summary>
        /// Duty assigned in a stage preview.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Title of the mission in a stage preview.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Brief of the mission in a stage preview.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Mode of the mission in a stage preview.
        /// </summary>
        public MissionModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// Files the mission in a stage preview may change.
        /// </summary>
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Workspace of the mission in a stage preview.
        /// </summary>
        public WorkspaceKindEnum? WorkspaceKind { get; set; } = null;

        /// <summary>
        /// Whether the pipeline of a stage preview is only the default.
        /// </summary>
        public bool PipelineIsDefault { get; set; } = false;
    }
}
