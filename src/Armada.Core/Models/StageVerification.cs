namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a reviewer says about the answer to one of its earlier findings, in a submitted verdict or result.
    /// </summary>
    public class StageVerification
    {
        /// <summary>
        /// Finding id.
        /// </summary>
        [JsonPropertyName("findingId")]
        [Required]
        [Description("The finding you raised earlier (fnd_...).")]
        public string FindingId { get; set; } = "";

        /// <summary>
        /// Verified or Reopened.
        /// </summary>
        [JsonPropertyName("result")]
        [Required]
        [AllowedValues("Verified", "Reopened")]
        [Description("Verified when you agree with the answer, Reopened when you do not.")]
        public string Result { get; set; } = "";

        /// <summary>
        /// Evidence.
        /// </summary>
        [JsonPropertyName("evidence")]
        [Required]
        [Description("What you checked.")]
        public string Evidence { get; set; } = "";
    }
}
