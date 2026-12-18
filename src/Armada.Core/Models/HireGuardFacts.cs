namespace Armada.Core.Models
{
    /// <summary>
    /// What the guards on a hire count, gathered before the hire is written.
    /// </summary>
    public class HireGuardFacts
    {
        /// <summary>
        /// Tenant of the organization.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The employee that hires.
        /// </summary>
        public string HirerEmployeeId { get; set; } = "";

        /// <summary>
        /// The manager the new employee would report to.
        /// </summary>
        public string ManagerEmployeeId { get; set; } = "";

        /// <summary>
        /// Lineage of the run that hires, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Levels below the root executive at which the new employee would stand.
        /// </summary>
        public long Depth { get; set; } = 0;

        /// <summary>
        /// Direct reports the manager has now, not counting retired ones.
        /// </summary>
        public long Reports { get; set; } = 0;

        /// <summary>
        /// Employees in the organization now, not counting retired ones.
        /// </summary>
        public long Headcount { get; set; } = 0;

        /// <summary>
        /// Hires by the hirer since the start of the day (UTC).
        /// </summary>
        public long HiresToday { get; set; } = 0;
    }
}
