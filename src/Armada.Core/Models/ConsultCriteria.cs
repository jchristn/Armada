namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of a consult page.
    /// </summary>
    public class ConsultCriteria
    {
        /// <summary>
        /// State.
        /// </summary>
        public ConsultStateEnum? State { get; set; } = null;

        /// <summary>
        /// The employee that asked or answered.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The consult these were asked from.
        /// </summary>
        public string? ParentConsultId { get; set; } = null;
    }
}
