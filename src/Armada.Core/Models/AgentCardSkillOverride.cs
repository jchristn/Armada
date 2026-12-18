namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A change to one skill of an Agent Card, or a skill added to it (AG-3.10). A field left null keeps the generated
    /// value. A skill an override adds needs a name and a description.
    /// </summary>
    public class AgentCardSkillOverride
    {
        /// <summary>
        /// The Id of a generated skill (duty-build, skill-skl_...), or a new key of lowercase letters, digits and hyphens.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name in place of the generated one.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Description in place of the generated one.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Tags in place of the generated ones.
        /// </summary>
        [CollectionBound(32)]
        public List<string>? Tags { get; set; } = null;

        /// <summary>
        /// Examples in place of the generated ones.
        /// </summary>
        [CollectionBound(16)]
        public List<string>? Examples { get; set; } = null;

        /// <summary>
        /// Leave the generated skill off the card.
        /// </summary>
        public bool Hidden { get; set; } = false;
    }
}
