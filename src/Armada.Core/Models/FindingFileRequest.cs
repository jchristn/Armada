namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A finding an employee raises.
    /// </summary>
    public class FindingFileRequest
    {
        /// <summary>
        /// What it is about.
        /// </summary>
        public FindingSubjectKindEnum? SubjectKind { get; set; } = null;

        /// <summary>
        /// Blocking or NonBlocking.
        /// </summary>
        public HandoffFindingSeverityEnum Severity { get; set; } = HandoffFindingSeverityEnum.Blocking;

        /// <summary>
        /// The situation, the requirement it breaks, and the expected and actual behavior.
        /// </summary>
        public string? Scenario { get; set; } = null;

        /// <summary>
        /// The correction asked for.
        /// </summary>
        public string? RequiredFix { get; set; } = null;

        /// <summary>
        /// What shows it.
        /// </summary>
        public string? Evidence { get; set; } = null;

        /// <summary>
        /// Mission it is about (msn_). Left out, the plan, specification or change the calling run works from.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Number of the plan slice it is about, from 1. Left out, the slice the calling run builds.
        /// </summary>
        public int? Slice { get; set; } = null;

        /// <summary>
        /// Artifact it is about.
        /// </summary>
        public string? ArtifactId { get; set; } = null;

        /// <summary>
        /// Affected file, relative to the repository.
        /// </summary>
        public string? File { get; set; } = null;

        /// <summary>
        /// Affected line.
        /// </summary>
        public int? Line { get; set; } = null;
    }
}
