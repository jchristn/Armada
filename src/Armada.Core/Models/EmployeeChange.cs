namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A change to an employee, raised after it was stored. The WebSocket sends it as employee.changed. It carries no part
    /// of the definition: a client reads the employee again with its own credential.
    /// </summary>
    public class EmployeeChange
    {
        #region Public-Members

        /// <summary>
        /// Event type on the WebSocket.
        /// </summary>
        public const string EventType = "employee.changed";

        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Tenant of the employee.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The only person, beside admins, who may see the employee, or null when the whole tenant may.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What happened.
        /// </summary>
        public EmployeeChangeKindEnum Kind { get; set; } = EmployeeChangeKindEnum.Updated;

        /// <summary>
        /// Status after the change.
        /// </summary>
        public EmployeeStatusEnum Status { get; set; } = EmployeeStatusEnum.Active;

        /// <summary>
        /// Manager after the change, or null for a root.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Active revision after the change.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// When it changed (UTC).
        /// </summary>
        public DateTime ChangedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeChange()
        {
        }

        /// <summary>
        /// Instantiate from the stored employee.
        /// </summary>
        /// <param name="employee">Employee after the change.</param>
        /// <param name="kind">What happened.</param>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public EmployeeChange(Employee employee, EmployeeChangeKindEnum kind)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            EmployeeId = employee.Id;
            TenantId = employee.TenantId;
            UserId = employee.Scope == ScopeEnum.UserSpecific ? employee.UserId : null;
            Name = employee.Name;
            Kind = kind;
            Status = employee.Status;
            ParentEmployeeId = employee.ParentEmployeeId;
            RevisionId = employee.CurrentRevisionId;
        }

        #endregion
    }
}
