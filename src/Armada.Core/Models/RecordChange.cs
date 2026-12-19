namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A stored record that clients show was created, changed or removed. It names the record and holds nothing of it: a
    /// client that shows it reads it again, with its own rights.
    /// </summary>
    public sealed class RecordChange
    {
        /// <summary>
        /// An update of the repositories that use a release.
        /// </summary>
        public const string PropagationChanged = "propagation.changed";

        /// <summary>
        /// A post where strangers read.
        /// </summary>
        public const string OutwardChanged = "outward.changed";

        /// <summary>
        /// A budget.
        /// </summary>
        public const string BudgetChanged = "budget.changed";

        /// <summary>
        /// What an employee may do without asking.
        /// </summary>
        public const string AuthorityChanged = "authority.changed";

        /// <summary>
        /// A package registry.
        /// </summary>
        public const string RegistryChanged = "registry.changed";

        /// <summary>
        /// WebSocket event type, one of the constants of this class.
        /// </summary>
        public string EventType { get; }

        /// <summary>
        /// Tenant of the record, or null for one of the server.
        /// </summary>
        public string? TenantId { get; }

        /// <summary>
        /// The record.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// The employee it is about, if any.
        /// </summary>
        public string? EmployeeId { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="eventType">WebSocket event type.</param>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="id">The record.</param>
        /// <param name="employeeId">The employee it is about, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when the event type or the id is missing.</exception>
        public RecordChange(string eventType, string? tenantId, string id, string? employeeId = null)
        {
            if (String.IsNullOrEmpty(eventType)) throw new ArgumentNullException(nameof(eventType));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            EventType = eventType;
            TenantId = tenantId;
            Id = id;
            EmployeeId = employeeId;
        }
    }
}
