namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// A Triage stage's decision about one item, submitted through <c>armada_submit_triage</c> (AG-6.13): a classification, a
    /// priority, the duplicates found and where the item goes.
    /// </summary>
    public class StageTriageSubmission
    {
        /// <summary>
        /// Most duplicates one decision may name.
        /// </summary>
        public const int MaxDuplicates = 50;

        /// <summary>
        /// What kind of item it is, for example bug, question or feature request.
        /// </summary>
        [JsonPropertyName("classification")]
        [Required]
        [Description("What kind of item this is, for example bug, question, feature request or spam.")]
        public string Classification { get; set; } = "";

        /// <summary>
        /// How urgent: urgent, high, normal or low.
        /// </summary>
        [JsonPropertyName("priority")]
        [Required]
        [AllowedValues("urgent", "high", "normal", "low")]
        [Description("How urgent the item is: urgent, high, normal or low.")]
        public string Priority { get; set; } = "";

        /// <summary>
        /// Items this one repeats.
        /// </summary>
        [JsonPropertyName("duplicates")]
        [Description("Earlier items this one repeats, each by its reference (an issue number, a link or an id).")]
        [CollectionBound(MaxDuplicates, Reason = "StageSubmissionValidator rejects more")]
        public List<StageTriageDuplicate> Duplicates { get; set; } = new List<StageTriageDuplicate>();

        /// <summary>
        /// Where the item goes.
        /// </summary>
        [JsonPropertyName("routing")]
        [Required]
        [Description("Where the item goes and why.")]
        public StageTriageRouting Routing { get; set; } = new StageTriageRouting();

        /// <summary>
        /// Brief plain-text summary of the item.
        /// </summary>
        [JsonPropertyName("summary")]
        [Required]
        [Description("The item in one or two plain sentences.")]
        public string Summary { get; set; } = "";
    }
}
