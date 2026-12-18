namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Payload of the employee.hired event.
    /// </summary>
    public class HiredEventPayload
    {
        /// <summary>
        /// The new employee.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The employee that hired, or null when a person did.
        /// </summary>
        public string? HirerEmployeeId { get; set; } = null;

        /// <summary>
        /// The new employee's manager, or null for a root employee.
        /// </summary>
        public string? ManagerEmployeeId { get; set; } = null;

        /// <summary>
        /// The template it was hired from, or null.
        /// </summary>
        public string? TemplateId { get; set; } = null;

        /// <summary>
        /// Origin of revision 1.
        /// </summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.Person;

        /// <summary>
        /// The authority items it was given.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> AuthorityItemIds { get; set; } = new List<string>();
    }
}
