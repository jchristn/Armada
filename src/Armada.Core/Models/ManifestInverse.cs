namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How a revert undoes one step of a manifest apply.
    /// </summary>
    public class ManifestInverse
    {
        /// <summary>
        /// What the revert does.
        /// </summary>
        public ManifestInverseKindEnum Kind { get; set; } = ManifestInverseKindEnum.None;

        /// <summary>
        /// Employee it concerns.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Revision to roll back to, for Rollback.
        /// </summary>
        public int? RevisionNumber { get; set; } = null;

        /// <summary>
        /// Revision the apply wrote. A revert leaves the employee alone when another revision came after it.
        /// </summary>
        public string? AppliedRevisionId { get; set; } = null;

        /// <summary>
        /// Whether the revert puts back the title, the description, the manager and sharing below.
        /// </summary>
        public bool RestoresPlace { get; set; } = false;

        /// <summary>
        /// Title before the apply.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Description before the apply.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Manager before the apply.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Whether it was shared before the apply.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Authority item the apply granted, for Revoke.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Prompt template, for RestoreTemplate.
        /// </summary>
        public string? TemplateName { get; set; } = null;

        /// <summary>
        /// Text the template had before the apply, for RestoreTemplate.
        /// </summary>
        public string? TemplateContent { get; set; } = null;

        /// <summary>
        /// Hash of the text the apply wrote. A revert leaves the template alone when it changed since.
        /// </summary>
        public string? AppliedContentHash { get; set; } = null;

        /// <summary>
        /// Skill ids attached before the apply, for RestoreSkills.
        /// </summary>
        [CollectionBound(EmployeeSkillsRequest.MaxSkills)]
        public List<string>? Skills { get; set; } = null;

        /// <summary>
        /// What was written over the Agent Card before the apply, for RestoreCard.
        /// </summary>
        public AgentCardOverrides? Card { get; set; } = null;

        /// <summary>
        /// The standing order as it was before the apply.
        /// </summary>
        public StandingOrderDefinition? StandingOrder { get; set; } = null;

        /// <summary>
        /// The envelope as it was before the apply; without limits when there was none.
        /// </summary>
        public EmployeeEnvelopeRequest? Envelope { get; set; } = null;
    }
}
