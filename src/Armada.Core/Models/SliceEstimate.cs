namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How large the planner expects a slice to be (plan contract v5, AG-6.2): the files it changes, the steps it takes
    /// and the context it needs. Every field is optional; the fit check compares each one it is given.
    /// </summary>
    public class SliceEstimate
    {
        /// <summary>
        /// Files the slice changes or adds (1 to 1000), or null when not estimated.
        /// </summary>
        [JsonPropertyName("files")]
        public int? Files { get; set; } = null;

        /// <summary>
        /// Steps the slice takes, counting each edit, command and check (1 to 1000), or null when not estimated.
        /// </summary>
        [JsonPropertyName("steps")]
        public int? Steps { get; set; } = null;

        /// <summary>
        /// Context, in tokens, the slice needs to read to do its work (1 to 100,000,000), or null when not estimated.
        /// </summary>
        [JsonPropertyName("contextTokens")]
        public int? ContextTokens { get; set; } = null;
    }
}
