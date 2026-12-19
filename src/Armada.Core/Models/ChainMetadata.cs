namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an Admiral says about a task it hands to another agent, in the metadata of the A2A message under
    /// <see cref="Key"/>: where the work came from and how many hands it has passed through (AG-4.16). The receiving side adds
    /// to the hop and never trusts it below one.
    /// </summary>
    public class ChainMetadata
    {
        /// <summary>
        /// The metadata key.
        /// </summary>
        public const string Key = "armada.dev";

        /// <summary>
        /// The sending Admiral's agent task.
        /// </summary>
        [JsonPropertyName("taskId")]
        public string? TaskId { get; set; } = null;

        /// <summary>
        /// The lineage the chain started in: the sender's own, or the context of the agent that asked the sender.
        /// </summary>
        [JsonPropertyName("lineageId")]
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Hands from agent to agent since the chain started, this one included.
        /// </summary>
        [JsonPropertyName("hop")]
        public int? Hop { get; set; } = null;

        /// <summary>
        /// The duty asked for, or null.
        /// </summary>
        [JsonPropertyName("duty")]
        public string? Duty { get; set; } = null;
    }
}
