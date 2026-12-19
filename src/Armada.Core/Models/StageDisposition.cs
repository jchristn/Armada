namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The answer to one finding in a submitted result.
    /// </summary>
    public class StageDisposition
    {
        /// <summary>
        /// Finding id.
        /// </summary>
        [JsonPropertyName("findingId")]
        [Required]
        [Description("The finding you answer (fnd_...).")]
        public string FindingId { get; set; } = "";

        /// <summary>
        /// How it is answered.
        /// </summary>
        [JsonPropertyName("disposition")]
        [Required]
        [AllowedValues("Fixed", "Rejected", "Deferred", "Duplicate")]
        [Description("Fixed, Rejected, Deferred or Duplicate.")]
        public string Disposition { get; set; } = "";

        /// <summary>
        /// Why.
        /// </summary>
        [JsonPropertyName("reason")]
        [Description("Why. Required unless the finding is fixed.")]
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Commit.
        /// </summary>
        [JsonPropertyName("commit")]
        [Description("The commit that fixes it, or null for the last commit of this run.")]
        public string? Commit { get; set; } = null;

        /// <summary>
        /// Objective.
        /// </summary>
        [JsonPropertyName("objectiveId")]
        [Description("For Deferred: the backlog objective that holds it (obj_...), or null to have one created.")]
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// The other finding.
        /// </summary>
        [JsonPropertyName("duplicateOf")]
        [Description("For Duplicate: the finding that says the same (fnd_...).")]
        public string? DuplicateOf { get; set; } = null;
    }
}
