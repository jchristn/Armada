namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A person who may talk to an executive, and whether that person may also approve what the executive asks for.
    /// </summary>
    public class OfficeMember
    {
        /// <summary>
        /// The executive (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The person (usr_ prefix).
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant of both.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Whether the person may approve for the executive. Default false.
        /// </summary>
        public bool CanApprove { get; set; } = false;

        /// <summary>
        /// The person who added the member, or null.
        /// </summary>
        public string? AddedByUserId { get; set; } = null;

        /// <summary>
        /// When the person was added.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
