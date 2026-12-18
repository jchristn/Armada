namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A job description an employee can be hired from: a title, duties, instructions and suggestions for the rest.
    /// </summary>
    public class EmployeeTemplate
    {
        #region Public-Members

        /// <summary>
        /// Id (etp_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.EmployeeTemplateIdPrefix, 24);

        /// <summary>
        /// Tenant that owns it, or null for a built-in one.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Short name, unique in the tenant, for example software-engineer.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Job title an employee hired from it takes.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// What the role is for, in one or two sentences.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Group of roles it belongs to, for example Engineering.
        /// </summary>
        public string? Category { get; set; } = null;

        /// <summary>
        /// Duties an employee hired from it holds.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties
        {
            get => _Duties;
            set => _Duties = value ?? new List<DutyEnum>();
        }

        /// <summary>
        /// Duties the role names that this version of Armada does not have yet. They take effect when a later version adds them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> PlannedDuties
        {
            get => _PlannedDuties;
            set => _PlannedDuties = value ?? new List<string>();
        }

        /// <summary>
        /// Instructions of the role. A hire from the template writes them into the employee's own prompt template. Null for a
        /// built-in template, whose employee uses the template of its duty.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Prompt template a hire uses when the template has no instructions of its own.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Skills the role usually needs, by name.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> SuggestedSkills
        {
            get => _SuggestedSkills;
            set => _SuggestedSkills = value ?? new List<string>();
        }

        /// <summary>
        /// What the role usually works on and may touch, in words, until envelopes exist.
        /// </summary>
        public string? SuggestedEnvelope { get; set; } = null;

        /// <summary>
        /// Captain priorities a hire starts with, usually by tier.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> SuggestedRouting
        {
            get => _SuggestedRouting;
            set => _SuggestedRouting = value ?? new List<EmployeeCaptainPriority>();
        }

        /// <summary>
        /// Name of the template of the role it usually reports to, or null for a top role.
        /// </summary>
        public string? ReportsTo { get; set; } = null;

        /// <summary>
        /// Where it came from.
        /// </summary>
        public EmployeeTemplateSourceEnum Source { get; set; } = EmployeeTemplateSourceEnum.Custom;

        /// <summary>
        /// Name of the library entry it was added from, or null.
        /// </summary>
        public string? LibraryName { get; set; } = null;

        /// <summary>
        /// Person that added or wrote it, or null.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// When it was created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private List<DutyEnum> _Duties = new List<DutyEnum>();
        private List<string> _PlannedDuties = new List<string>();
        private List<string> _SuggestedSkills = new List<string>();
        private List<EmployeeCaptainPriority> _SuggestedRouting = new List<EmployeeCaptainPriority>();

        #endregion
    }
}
