namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What reorganizing a tenant into the company structure changes (renames, new managers, new employees, moves), and
    /// after an apply what became of each step. No steps means the tenant has the company structure already.
    /// </summary>
    public class CompanyReorganizationPlan
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The steps, in the order an apply runs them: each role after the one it reports to.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per built-in employee")]
        public List<CompanyReorganizationStep> Steps
        {
            get => _Steps;
            set => _Steps = value ?? new List<CompanyReorganizationStep>();
        }

        /// <summary>
        /// True when the tenant has the company structure: nothing to change (a name a person gave is kept and changes nothing).
        /// </summary>
        public bool InPlace
        {
            get { return !_Steps.Any(s => s.Kind != CompanyReorganizationStepKindEnum.KeepName || s.ManagerName != null); }
        }

        /// <summary>
        /// True when this is the result of an apply, false for a preview.
        /// </summary>
        public bool Applied { get; set; } = false;

        /// <summary>
        /// The Needs You item that asks about it (aap_ prefix), or null when none was raised.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// The state of that item, or null.
        /// </summary>
        public ProposalStatusEnum? ProposalStatus { get; set; } = null;

        /// <summary>
        /// True when a person declined the reorganization. Armada does not ask again; it can still be applied by hand.
        /// </summary>
        public bool Declined
        {
            get { return ProposalStatus == ProposalStatusEnum.Rejected; }
        }

        private List<CompanyReorganizationStep> _Steps = new List<CompanyReorganizationStep>();

        /// <summary>
        /// The steps as lines, for the Needs You item and the CLI, in English.
        /// </summary>
        /// <returns>The text.</returns>
        public string Describe()
        {
            return String.Join("\n", _Steps.Select(s => "- " + s.Describe()));
        }
    }
}
