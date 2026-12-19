namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// What a Release stage submits through <c>armada_submit_release</c> (AG-8.10): the version it proposes or published, what it
    /// pushed where, the notes and the evidence. Armada checks every push with the registry itself; a submission alone proves none.
    /// </summary>
    public class StageReleaseSubmission
    {
        /// <summary>
        /// Most artifacts one submission may name.
        /// </summary>
        public const int MaxArtifacts = 100;

        /// <summary>
        /// Most entries of evidence.
        /// </summary>
        public const int MaxEvidence = 50;

        /// <summary>
        /// The version.
        /// </summary>
        [JsonPropertyName("version")]
        [Required]
        [Description("The version, as MAJOR.MINOR.PATCH with an optional suffix such as -rc.1.")]
        public string Version { get; set; } = "";

        /// <summary>
        /// Why that version. For a Prepare stage.
        /// </summary>
        [JsonPropertyName("versionReason")]
        [Description("Why this version and not a smaller or larger step. Say what breaks callers, if anything does.")]
        public string? VersionReason { get; set; } = null;

        /// <summary>
        /// The artifacts, each with its hash and where it went.
        /// </summary>
        [JsonPropertyName("artifacts")]
        [Description("Every artifact: its file name, SHA-256, and once pushed the registry and address it went to. Empty while the release is prepared.")]
        [CollectionBound(MaxArtifacts, Reason = "StageSubmissionValidator rejects more")]
        public List<StageReleaseArtifact> Artifacts { get; set; } = new List<StageReleaseArtifact>();

        /// <summary>
        /// The tag.
        /// </summary>
        [JsonPropertyName("tag")]
        [Description("The git tag of the release. Armada pushes it after the release is confirmed; do not push it.")]
        public string? Tag { get; set; } = null;

        /// <summary>
        /// Release notes as markdown.
        /// </summary>
        [JsonPropertyName("notes")]
        [Description("Release notes as markdown, for the people who use the package.")]
        public string? Notes { get; set; } = null;

        /// <summary>
        /// What was checked and what it showed.
        /// </summary>
        [JsonPropertyName("evidence")]
        [Description("What you ran or checked and what it showed, one entry each.")]
        [CollectionBound(MaxEvidence, Reason = "StageSubmissionValidator rejects more")]
        public List<string> Evidence { get; set; } = new List<string>();

        /// <summary>
        /// Brief plain-text summary.
        /// </summary>
        [JsonPropertyName("summary")]
        [Required]
        [Description("What you did, in one or two plain sentences. Never a key or any other secret.")]
        public string Summary { get; set; } = "";
    }
}
