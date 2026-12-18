namespace Armada.Core.Models
{
    /// <summary>
    /// Set one guard limit for the tenant, or for an executive and everyone below it.
    /// </summary>
    public class GuardSetRequest
    {
        /// <summary>
        /// Name of the setting, such as lineageWork.
        /// </summary>
        public string? Setting { get; set; } = null;

        /// <summary>
        /// Whether the guard is on. Null keeps what is in force.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// The limit, at least 1. Null keeps what is in force.
        /// </summary>
        public long? Limit { get; set; } = null;

        /// <summary>
        /// The executive whose team it is for, or null for the tenant. A team may be stricter than the tenant and never looser.
        /// </summary>
        public string? EmployeeId { get; set; } = null;
    }
}
