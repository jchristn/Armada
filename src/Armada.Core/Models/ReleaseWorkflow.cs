namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A release that a workflow of the repository publishes (AG-8.20).
    /// </summary>
    public class ReleaseWorkflow
    {
        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// How the workflow is started.
        /// </summary>
        public ReleasePublisherEnum Publisher { get; set; } = ReleasePublisherEnum.WorkflowDispatch;

        /// <summary>
        /// File name of the workflow, or null for a tag that any workflow may watch.
        /// </summary>
        public string? Workflow { get; set; } = null;

        /// <summary>
        /// The approved version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// The approved commit.
        /// </summary>
        public string Commit { get; set; } = "";

        /// <summary>
        /// The tag of the release.
        /// </summary>
        public string TagName { get; set; } = "";

        /// <summary>
        /// The approval it was started under.
        /// </summary>
        public string ApprovalId { get; set; } = "";

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ReleaseWorkflowStateEnum State { get; set; } = ReleaseWorkflowStateEnum.Claimed;

        /// <summary>
        /// The run at GitHub, or null until it is found.
        /// </summary>
        public long? RunId { get; set; } = null;

        /// <summary>
        /// Link to the run.
        /// </summary>
        public string? RunUrl { get; set; } = null;

        /// <summary>
        /// What it waits for, or why it failed.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The employee that started it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// When it was started.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the run finished, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
