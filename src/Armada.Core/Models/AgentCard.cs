namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// An employee's Agent Card in the shape of A2A 1.0 (AG-3.10). Its JSON, written with camel-case names, is a card any A2A
    /// client reads. Armada generates it from the employee's active revision and applies the overrides a person or the
    /// employee's manager wrote. Phase 4 serves it at <c>/a2a/{tenant}/{handle}/.well-known/agent-card.json</c>, signed.
    /// </summary>
    public class AgentCard
    {
        /// <summary>
        /// The employee's name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What the employee does.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Where the employee is reached, preferred first: the address its handle gives, once per protocol binding.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AgentCardInterface> SupportedInterfaces { get; set; } = new List<AgentCardInterface>();

        /// <summary>
        /// Who provides the agent.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AgentCardProvider? Provider { get; set; } = null;

        /// <summary>
        /// The number of the employee's active revision.
        /// </summary>
        public string Version { get; set; } = "1";

        /// <summary>
        /// Where the agent is documented, when an override sets it.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DocumentationUrl { get; set; } = null;

        /// <summary>
        /// What the protocol endpoint offers.
        /// </summary>
        public AgentCardCapabilities Capabilities { get; set; } = new AgentCardCapabilities();

        /// <summary>
        /// Media types the agent accepts, for every skill that does not name its own.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> DefaultInputModes { get; set; } = new List<string>();

        /// <summary>
        /// Media types the agent answers with, for every skill that does not name its own.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> DefaultOutputModes { get; set; } = new List<string>();

        /// <summary>
        /// A skill per duty and per skill of the employee, with the overrides applied.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AgentCardSkill> Skills { get; set; } = new List<AgentCardSkill>();

        /// <summary>
        /// An icon, when an override sets one.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? IconUrl { get; set; } = null;
    }
}
