namespace Armada.Core.Services.Organization
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// One step of a manifest apply with what it needs to run: the step as callers see it and the write behind it.
    /// </summary>
    internal sealed class ManifestPlannedStep
    {
        internal ManifestStep Step { get; }

        internal ManifestEmployee Entry { get; }

        /// <summary>
        /// The employee to hire, for Create. Its manager is set when the step runs.
        /// </summary>
        internal Employee? Draft { get; set; } = null;

        /// <summary>
        /// The change, for Change.
        /// </summary>
        internal EmployeeUpdateRequest? Update { get; set; } = null;

        /// <summary>
        /// Name of the manager, for Create and Move, or null for the top of a tree.
        /// </summary>
        internal string? ManagerName { get; set; } = null;

        /// <summary>
        /// The authority to grant, for GrantAuthority.
        /// </summary>
        internal AuthorityGrantRequest? Grant { get; set; } = null;

        /// <summary>
        /// Prompt template, for CreateTemplate and ChangeTemplate.
        /// </summary>
        internal string? TemplateName { get; set; } = null;

        /// <summary>
        /// Text the template gets, for CreateTemplate and ChangeTemplate.
        /// </summary>
        internal string? TemplateContent { get; set; } = null;

        /// <summary>
        /// Skill ids the employee gets, for SetSkills.
        /// </summary>
        internal List<string>? SkillIds { get; set; } = null;

        /// <summary>
        /// What is written over the card, for SetCard.
        /// </summary>
        internal AgentCardOverrides? Card { get; set; } = null;

        /// <summary>
        /// The two teams to join, for ConnectTeams.
        /// </summary>
        internal ManifestTeamConnection? Connection { get; set; } = null;

        // The standing order to set, and the one it changes, or null when it is new.
        internal StandingOrderRequest? Order { get; set; } = null;

        internal string? OrderId { get; set; } = null;

        internal EmployeeEnvelopeRequest? Envelope { get; set; } = null;

        internal ManifestPlannedStep(ManifestStep step, ManifestEmployee entry)
        {
            Step = step;
            Entry = entry;
        }
    }
}
