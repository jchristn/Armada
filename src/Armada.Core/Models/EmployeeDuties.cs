namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Services;

    /// <summary>
    /// The duties of an employee.
    /// </summary>
    public class EmployeeDuties
    {
        #region Public-Members

        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The duties, in the employee's order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeDuty> Duties { get; set; } = new List<EmployeeDuty>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeDuties()
        {
        }

        /// <summary>
        /// Instantiate from an employee.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public EmployeeDuties(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            EmployeeId = employee.Id;
            Duties = employee.Duties.Select(duty => new EmployeeDuty(DutyCatalog.For(duty))).ToList();
        }

        #endregion
    }
}
