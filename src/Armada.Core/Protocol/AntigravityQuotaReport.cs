namespace Armada.Core.Protocol
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The document <c>agy usage --json</c> prints (verified on <c>agy</c> 1.6.7). The command runs no model turn.
    /// </summary>
    public class AntigravityQuotaReport
    {
        /// <summary>
        /// Command status (SUCCESS or ERROR, see <see cref="AntigravityResult"/>), or null.
        /// </summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; } = null;

        /// <summary>
        /// Error text of a failed command, or null.
        /// </summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>
        /// The structured answer of the command, or null.
        /// </summary>
        [JsonPropertyName("command")]
        public AntigravityQuotaCommand? Command { get; set; } = null;
    }
}
