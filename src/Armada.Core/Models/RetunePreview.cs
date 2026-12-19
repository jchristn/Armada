namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a retune would do, and what would refuse it, without changing anything.
    /// </summary>
    public class RetunePreview
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Employee name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Classes the change touches.
        /// </summary>
        [CollectionBound(16, Reason = "One per retune class")]
        public List<RetuneClassEnum> Classes { get; set; } = new List<RetuneClassEnum>();

        /// <summary>
        /// The diff against the definition in use.
        /// </summary>
        [CollectionBound(64, Reason = "One per field of a definition")]
        public List<DefinitionChange> Changes { get; set; } = new List<DefinitionChange>();

        /// <summary>
        /// Origin the revision would get, as the server derives it.
        /// </summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.Person;

        /// <summary>
        /// What was found for each cited record.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<RetuneEvidenceCheck> Evidence { get; set; } = new List<RetuneEvidenceCheck>();

        /// <summary>
        /// How the employee did in the last thirty days, as Insights counts it: first-pass rate, rework, findings upheld, wake
        /// yield and attention caused. A value says itself when it rests on too little. Empty when the caller may not read it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<InsightValue> Performance { get; set; } = new List<InsightValue>();

        /// <summary>
        /// Fields the change touches that a person locked.
        /// </summary>
        [CollectionBound(64, Reason = "One per field of a definition")]
        public List<string> LockedFields { get; set; } = new List<string>();

        /// <summary>
        /// Number of an earlier revision with the same definition, when the change goes back to one.
        /// </summary>
        public int? MatchesRevision { get; set; } = null;

        /// <summary>
        /// What carrying it out would do.
        /// </summary>
        public RetuneEffectEnum Effect { get; set; } = RetuneEffectEnum.Activates;

        /// <summary>
        /// Whether it would be carried out.
        /// </summary>
        public bool Allowed { get; set; } = false;

        /// <summary>
        /// Whether a person must make or approve it: it goes back to an earlier definition, or reaches a class the
        /// caller's authority does not cover.
        /// </summary>
        public bool NeedsApproval { get; set; } = false;

        /// <summary>
        /// Why it would be refused. Empty when it is allowed.
        /// </summary>
        [CollectionBound(16, Reason = "One per rule a retune breaks")]
        public List<OrganizationRefusal> Refusals { get; set; } = new List<OrganizationRefusal>();

        /// <summary>
        /// Project profile the override would be written to, when the change is aimed at a vessel or fleet and one exists.
        /// </summary>
        public string? ProjectProfileId { get; set; } = null;

        /// <summary>
        /// The effect in one sentence.
        /// </summary>
        public string Explanation { get; set; } = "";
    }
}
