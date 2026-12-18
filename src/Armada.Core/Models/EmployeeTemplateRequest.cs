namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A template a person writes, or the change to one. On a change, a field left null stays as it is.
    /// </summary>
    public class EmployeeTemplateRequest
    {
        /// <summary>
        /// Short name, unique in the tenant. Required to create.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Job title. Required to create.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the role is for.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Group of roles.
        /// </summary>
        public string? Category { get; set; } = null;

        /// <summary>
        /// Duties. Required to create.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Instructions of the role.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Prompt template a hire uses when there are no instructions.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Skills the role usually needs.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? SuggestedSkills { get; set; } = null;

        /// <summary>
        /// What the role usually works on, in words.
        /// </summary>
        public string? SuggestedEnvelope { get; set; } = null;

        /// <summary>
        /// Captain priorities a hire starts with.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? SuggestedRouting { get; set; } = null;

        /// <summary>
        /// Name of the template of the role it reports to.
        /// </summary>
        public string? ReportsTo { get; set; } = null;
    }
}
