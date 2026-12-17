namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Outcome of a write to an employee. A surface maps the status to its own answer.
    /// </summary>
    public sealed class EmployeeWriteResult
    {
        #region Public-Members

        /// <summary>
        /// Outcome.
        /// </summary>
        public EmployeeWriteStatusEnum Status { get; set; } = EmployeeWriteStatusEnum.Ok;

        /// <summary>
        /// The employee as stored, when the write succeeded.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// The revision the write added. Null when the definition did not change.
        /// </summary>
        public EmployeeRevision? Revision { get; set; } = null;

        /// <summary>
        /// Why the organization tree refused the change. Set only when the status is TreeRefused.
        /// </summary>
        public OrganizationTreeRefusalEnum? TreeRefusal { get; set; } = null;

        /// <summary>
        /// Why the write was refused.
        /// </summary>
        public string Message { get; set; } = "";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// A write that succeeded.
        /// </summary>
        /// <param name="employee">The employee as stored.</param>
        /// <param name="revision">The revision the write added, or null.</param>
        /// <returns>The result.</returns>
        public static EmployeeWriteResult Success(Employee employee, EmployeeRevision? revision)
        {
            return new EmployeeWriteResult { Employee = employee, Revision = revision };
        }

        /// <summary>
        /// A write that was refused.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <param name="message">Reason.</param>
        /// <returns>The result.</returns>
        public static EmployeeWriteResult Fail(EmployeeWriteStatusEnum status, string message)
        {
            return new EmployeeWriteResult { Status = status, Message = message };
        }

        #endregion
    }
}
