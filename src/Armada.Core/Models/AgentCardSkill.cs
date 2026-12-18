namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// One skill on an Agent Card (A2A 1.0 AgentSkill): a duty of the employee, a skill attached to it, or one an override
    /// added.
    /// </summary>
    public class AgentCardSkill
    {
        /// <summary>
        /// Stable key: duty-{duty} for a duty, skill-{skill id} for a skill, or the key an override chose.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What the employee does with it.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Keywords; the directory searches them as tags.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>
        /// Requests the skill answers, as a caller would write them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Examples { get; set; } = null;
    }
}
