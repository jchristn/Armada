namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A line between two subtrees, so that their employees may contact each other (AG-3.11). Their common manager sets it
    /// for two teams below it, and a person sets it across organizations.
    /// </summary>
    public class TeamConnection
    {
        /// <summary>
        /// ID (tcn_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.TeamConnectionIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Top of the first subtree. Of the two, the one with the smaller ID.
        /// </summary>
        public string FirstEmployeeId { get; set; } = "";

        /// <summary>
        /// Its name, when it is read.
        /// </summary>
        public string? FirstEmployeeName { get; set; } = null;

        /// <summary>
        /// Top of the second subtree.
        /// </summary>
        public string SecondEmployeeId { get; set; } = "";

        /// <summary>
        /// Its name, when it is read.
        /// </summary>
        public string? SecondEmployeeName { get; set; } = null;

        /// <summary>
        /// Why the teams are joined.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The person that joined them.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// The manager that joined them, when an employee did.
        /// </summary>
        public string? CreatedByEmployeeId { get; set; } = null;

        /// <summary>
        /// When.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last change.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
