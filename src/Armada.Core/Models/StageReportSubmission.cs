namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// A Research stage's report, submitted through <c>armada_submit_report</c> (AG-6.13): a summary, the body as text or as
    /// an artifact, the sources with their links, and a stated confidence.
    /// </summary>
    public class StageReportSubmission
    {
        /// <summary>
        /// Most sources a report may carry.
        /// </summary>
        public const int MaxSources = 100;

        /// <summary>
        /// Longest body, in characters, when it is given as text.
        /// </summary>
        public const int MaxBodyLength = 200000;

        /// <summary>
        /// Brief plain-text summary: the answer in a few sentences.
        /// </summary>
        [JsonPropertyName("summary")]
        [Required]
        [Description("The answer in a few plain sentences.")]
        public string Summary { get; set; } = "";

        /// <summary>
        /// The report itself, as markdown, or null when <see cref="BodyArtifactId"/> names it.
        /// </summary>
        [JsonPropertyName("body")]
        [Description("The full report as markdown. Leave it out when bodyArtifactId names an artifact that holds it.")]
        public string? Body { get; set; } = null;

        /// <summary>
        /// The artifact (atf_) that holds the report, or null when <see cref="Body"/> holds it.
        /// </summary>
        [JsonPropertyName("bodyArtifactId")]
        [Description("The artifact (atf_) that holds the full report, for a report too long to send as body.")]
        public string? BodyArtifactId { get; set; } = null;

        /// <summary>
        /// Where the findings come from.
        /// </summary>
        [JsonPropertyName("sources")]
        [Required]
        [Description("Every source the report relies on, each with a link.")]
        [CollectionBound(MaxSources, Reason = "StageSubmissionValidator rejects more")]
        public List<StageReportSource> Sources { get; set; } = new List<StageReportSource>();

        /// <summary>
        /// How sure the report is: high, medium or low.
        /// </summary>
        [JsonPropertyName("confidence")]
        [Required]
        [AllowedValues("high", "medium", "low")]
        [Description("How sure you are of the answer: high, medium or low.")]
        public string Confidence { get; set; } = "";

        /// <summary>
        /// Why the confidence is what it is, or null.
        /// </summary>
        [JsonPropertyName("confidenceReason")]
        [Description("What would make the answer more certain, or why it is already certain.")]
        public string? ConfidenceReason { get; set; } = null;
    }
}
