namespace Armada.Core.Models
{
    /// <summary>
    /// What an event about a secret grant carries: ids, never a value.
    /// </summary>
    public class SecretGrantEventPayload
    {
        /// <summary>
        /// Grant (sgr_).
        /// </summary>
        public string GrantId { get; set; } = "";

        /// <summary>
        /// Secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Employee (emp_) that receives it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Workflow profile (wfp_) that receives it, or null.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// Tool server of the employee that receives it, or null.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// The grant it was passed down from, or null.
        /// </summary>
        public string? SourceGrantId { get; set; } = null;

        /// <summary>
        /// The person who acted, or null.
        /// </summary>
        public string? UserId { get; set; } = null;
    }
}
