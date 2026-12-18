namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a hire would do, and what would refuse it or send it to a person. Nothing is created.
    /// </summary>
    public class HirePreview
    {
        /// <summary>
        /// What the hire would become.
        /// </summary>
        public HireOutcomeEnum Outcome { get; set; } = HireOutcomeEnum.Hired;

        /// <summary>
        /// Why it would be requested or refused, or null when it would be hired.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// Code of the refusal or request (GuardTripped, AuthorityRequired), or null.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// The guard that would trip, or null.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// The employee as it would be created. Its id is empty.
        /// </summary>
        public Employee Employee { get; set; } = new Employee();

        /// <summary>
        /// Template it would be hired from, or null.
        /// </summary>
        public string? TemplateId { get; set; } = null;

        /// <summary>
        /// Origin of its first revision: Person for a person's hire, PersonDirected when a person's message started the turn
        /// that hires, otherwise SelfInitiated.
        /// </summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.Person;

        /// <summary>
        /// The employee that hires, or null for a person.
        /// </summary>
        public string? HirerEmployeeId { get; set; } = null;

        /// <summary>
        /// Authority asked for, and what of each would be given.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<HireAuthorityLine> Authority { get; set; } = new List<HireAuthorityLine>();

        /// <summary>
        /// The guards on a hire by an employee, with their limits. Empty for a person's hire, which no guard counts.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<HireGuardLine> Guards { get; set; } = new List<HireGuardLine>();
    }
}
