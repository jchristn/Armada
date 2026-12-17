namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One version of an employee's definition, with who wrote it, on whose direction and why. Only its state changes after
    /// it is written.
    /// </summary>
    public class EmployeeRevision
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (erv_ prefix).
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when the value is null or empty.</exception>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee the revision belongs to.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Number within the employee, from 1. The database assigns it.
        /// </summary>
        public int Number { get; set; } = 0;

        /// <summary>
        /// State.
        /// </summary>
        public EmployeeRevisionStateEnum State { get; set; } = EmployeeRevisionStateEnum.Active;

        /// <summary>
        /// How the revision came about.
        /// </summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.Person;

        /// <summary>
        /// The person who wrote it, when a person did.
        /// </summary>
        public string? AuthorUserId { get; set; } = null;

        /// <summary>
        /// The employee that wrote it, when an employee did.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// The person on whose direction an agent wrote it.
        /// </summary>
        public string? DirectedByUserId { get; set; } = null;

        /// <summary>
        /// Why the definition changed.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Ids of the records that support the change, such as missions and findings.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Evidence
        {
            get => _Evidence;
            set => _Evidence = value ?? new List<string>();
        }

        /// <summary>
        /// The definition.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when the value is null.</exception>
        public EmployeeDefinition Definition
        {
            get => _Definition;
            set => _Definition = value ?? throw new ArgumentNullException(nameof(Definition));
        }

        /// <summary>
        /// SHA-256 of the definition. Two revisions with the same hash hold the same definition.
        /// </summary>
        public string ContentHash { get; set; } = "";

        /// <summary>
        /// For a rollback, the revision whose definition was restored.
        /// </summary>
        public string? RestoredRevisionId { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.EmployeeRevisionIdPrefix, 24);
        private List<string> _Evidence = new List<string>();
        private EmployeeDefinition _Definition = new EmployeeDefinition();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeRevision()
        {
        }

        /// <summary>
        /// Instantiate from an employee: its ids, its definition and the hash of it.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="origin">How the revision came about.</param>
        /// <param name="promptTemplateContent">Text of the employee's prompt template, or null when there is none to hold.</param>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public EmployeeRevision(Employee employee, EmployeeRevisionOriginEnum origin, string? promptTemplateContent = null)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            TenantId = employee.TenantId;
            EmployeeId = employee.Id;
            Origin = origin;
            Definition = EmployeeDefinition.From(employee, promptTemplateContent);
            ContentHash = Definition.ComputeHash();
        }

        #endregion
    }
}
