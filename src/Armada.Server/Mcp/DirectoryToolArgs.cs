namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Arguments of the directory, Agent Card, skill and team connection tools (AG-3.8 to AG-3.11).
    /// </summary>
    public class DirectoryToolArgs : PagingArgs
    {
        /// <summary>
        /// Duty to find (find_employees).
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Skill ID or name to find (find_employees).
        /// </summary>
        public string? Skill { get; set; } = null;

        /// <summary>
        /// Tag to find (find_employees).
        /// </summary>
        public string? Tag { get; set; } = null;

        /// <summary>
        /// Words to find (find_employees).
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// For a person: the employee to measure reach from (find_employees).
        /// </summary>
        public string? From { get; set; } = null;

        /// <summary>
        /// Employee the call concerns: the card's employee, or the employee a skill reaches.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Skill ID (skl_ prefix).
        /// </summary>
        public string? SkillId { get; set; } = null;

        /// <summary>
        /// Skill name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Description: of a skill, or written over a card.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Skill category.
        /// </summary>
        public string? Category { get; set; } = null;

        /// <summary>
        /// Skill content, in markdown.
        /// </summary>
        public string? Content { get; set; } = null;

        /// <summary>
        /// Whether the skill is active.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Who has the skill.
        /// </summary>
        public SkillReachEnum? Reach { get; set; } = null;

        /// <summary>
        /// Card documentation URL.
        /// </summary>
        public string? DocumentationUrl { get; set; } = null;

        /// <summary>
        /// Card icon URL.
        /// </summary>
        public string? IconUrl { get; set; } = null;

        /// <summary>
        /// Card provider organization.
        /// </summary>
        public string? ProviderOrganization { get; set; } = null;

        /// <summary>
        /// Card provider URL.
        /// </summary>
        public string? ProviderUrl { get; set; } = null;

        /// <summary>
        /// Card input media types.
        /// </summary>
        [CollectionBound(16)]
        public List<string>? DefaultInputModes { get; set; } = null;

        /// <summary>
        /// Card output media types.
        /// </summary>
        [CollectionBound(16)]
        public List<string>? DefaultOutputModes { get; set; } = null;

        /// <summary>
        /// Card skill overrides.
        /// </summary>
        [CollectionBound(AgentCardOverrides.MaxSkills)]
        public List<AgentCardSkillOverride>? Skills { get; set; } = null;

        /// <summary>
        /// One side of a team connection.
        /// </summary>
        public string? FirstEmployeeId { get; set; } = null;

        /// <summary>
        /// The other side of a team connection.
        /// </summary>
        public string? SecondEmployeeId { get; set; } = null;

        /// <summary>
        /// Team connection ID (tcn_ prefix).
        /// </summary>
        public string? TeamConnectionId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
