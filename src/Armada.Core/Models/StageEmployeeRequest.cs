namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Asks who does a stage.
    /// </summary>
    public class StageEmployeeRequest
    {
        /// <summary>
        /// Tenant of the work, or null for the default tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person the work belongs to. Their private employees count too.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Employee id or name the mission or voyage assigns, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the mission or voyage asks for, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Pipeline stage, or null for a mission outside a pipeline.
        /// </summary>
        public PipelineStage? Stage { get; set; } = null;
    }
}
