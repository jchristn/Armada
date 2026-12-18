namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A person's lock on an employee's definition, or on one field of it, against retuning. A retune that touches a locked
    /// field is refused with Locked. Nothing else is held: a person can still change the employee directly.
    /// </summary>
    public class EmployeeLock
    {
        /// <summary>
        /// The field that stands for the whole definition.
        /// </summary>
        public const string WholeDefinition = "*";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Field of the definition, or * for all of it.
        /// </summary>
        public string Field { get; set; } = WholeDefinition;

        /// <summary>
        /// Person who locked it.
        /// </summary>
        public string? LockedByUserId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// When (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
