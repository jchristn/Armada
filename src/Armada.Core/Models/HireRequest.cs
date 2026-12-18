namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A hire: who to create, from which template or definition, under which manager, on which captains and with what
    /// authority asked for.
    /// </summary>
    public class HireRequest
    {
        /// <summary>
        /// Name of the new employee, unique in the tenant.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Job title. Defaults to the template's.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What it does. Defaults to the template's.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Template to hire from, by id (etp_ prefix) or name. Null hires from the definition written out here.
        /// </summary>
        public string? TemplateId { get; set; } = null;

        /// <summary>
        /// Duties. Defaults to the template's, and to General with neither.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Instructions of the role, written into the employee's own prompt template. Defaults to the template's.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Prompt template to use when there are no instructions. Defaults to that of the first duty.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Manager: the hirer or an employee below it. An employee that hires and names none is the manager itself.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Preferred captain, inside the captains the hirer may use.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Captain priorities. Defaults to the template's suggested routing.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// Authority asked for. An employee that hires gets what it asks cut down to what the hirer may pass down.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityGrantRequest>? Authority { get; set; } = null;

        /// <summary>
        /// Why, kept on the first revision.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
