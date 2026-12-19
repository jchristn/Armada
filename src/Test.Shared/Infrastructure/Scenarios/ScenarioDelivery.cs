namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;

    /// <summary>
    /// A signed delivery to a trigger that a person made. The trigger is made the first time its name is used.
    /// </summary>
    public sealed class ScenarioDelivery
    {
        /// <summary>
        /// Name of the trigger.
        /// </summary>
        public string Trigger { get; set; } = "";

        /// <summary>
        /// Kind: GitHub or Webhook.
        /// </summary>
        public TriggerKindEnum Kind { get; set; } = TriggerKindEnum.GitHub;

        /// <summary>
        /// What the trigger starts.
        /// </summary>
        public TriggerTargetKindEnum Target { get; set; } = TriggerTargetKindEnum.StandingOrder;

        /// <summary>
        /// Employee it reaches.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Title of the standing order it wakes.
        /// </summary>
        public string? Order { get; set; } = null;

        /// <summary>
        /// The part of the employee's authority that the work a delivery starts may use.
        /// </summary>
        public List<AuthorityKindEnum> Authority { get; set; } = new List<AuthorityKindEnum>();

        /// <summary>
        /// Filter of the trigger: the repository, for GitHub.
        /// </summary>
        public string? Filter { get; set; } = null;

        /// <summary>
        /// GitHub event.
        /// </summary>
        public string Event { get; set; } = "issues";

        /// <summary>
        /// The payload.
        /// </summary>
        public JsonNode? Payload { get; set; } = null;
    }
}
