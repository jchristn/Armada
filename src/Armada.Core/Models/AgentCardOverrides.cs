namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a person or an employee's manager writes over its generated Agent Card (AG-3.10). A field left null takes the
    /// generated value. Writing the overrides replaces all of them.
    /// </summary>
    public class AgentCardOverrides
    {
        /// <summary>
        /// Description in place of the employee's own.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Where the agent is documented. An absolute http or https URL.
        /// </summary>
        public string? DocumentationUrl { get; set; } = null;

        /// <summary>
        /// An icon. An absolute http or https URL.
        /// </summary>
        public string? IconUrl { get; set; } = null;

        /// <summary>
        /// Name of the providing organization in place of the tenant's.
        /// </summary>
        public string? ProviderOrganization { get; set; } = null;

        /// <summary>
        /// Web site of the providing organization in place of the Admiral's address.
        /// </summary>
        public string? ProviderUrl { get; set; } = null;

        /// <summary>
        /// Media types the agent accepts in place of text/plain and application/json.
        /// </summary>
        [CollectionBound(16)]
        public List<string>? DefaultInputModes { get; set; } = null;

        /// <summary>
        /// Media types the agent answers with in place of text/plain and application/json.
        /// </summary>
        [CollectionBound(16)]
        public List<string>? DefaultOutputModes { get; set; } = null;

        /// <summary>
        /// Changes to the generated skills, by their Id, and skills to add under a key of their own.
        /// </summary>
        [CollectionBound(AgentCardOverrides.MaxSkills)]
        public List<AgentCardSkillOverride> Skills { get; set; } = new List<AgentCardSkillOverride>();

        /// <summary>
        /// The most skill overrides an employee holds.
        /// </summary>
        public const int MaxSkills = 64;
    }
}
