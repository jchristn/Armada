namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A change of who outside the tree may reach an employee over A2A (AG-4.5).
    /// </summary>
    public class EmployeeExposureRequest
    {
        /// <summary>
        /// The exposure: None, Tenant or Public. Required: a request without it, or with its name misspelled, is refused
        /// instead of closing the employee.
        /// </summary>
        public EmployeeExposureEnum? Exposure { get; set; } = null;
    }
}
