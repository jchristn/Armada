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
        /// Duty the work has already, or null. When the employee named has several duties and none is asked for, it keeps this one
        /// if the employee's name stands for it.
        /// </summary>
        public DutyEnum? PresentDuty { get; set; } = null;

        /// <summary>
        /// Pipeline stage, or null for a mission outside a pipeline.
        /// </summary>
        public PipelineStage? Stage { get; set; } = null;

        /// <summary>
        /// Employee that dispatches the work (an executive or a manager), or null when a person does. With one, a stage whose
        /// duty no employee was named for goes to the nearest employee below it with the duty, then to a shared employee
        /// with the duty, before the built-in one.
        /// </summary>
        public string? DispatchingEmployeeId { get; set; } = null;
    }
}
