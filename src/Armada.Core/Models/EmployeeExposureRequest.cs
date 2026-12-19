namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A change of who outside the tree may reach an employee over A2A (AG-4.5).
    /// </summary>
    public class EmployeeExposureRequest
    {
        /// <summary>
        /// The exposure: None, Tenant or Public.
        /// </summary>
        public EmployeeExposureEnum Exposure { get; set; } = EmployeeExposureEnum.None;
    }
}
