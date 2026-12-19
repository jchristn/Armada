namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One act in the record of a release (AG-8.21).
    /// </summary>
    public class ReleaseAuditAct
    {
        /// <summary>
        /// What it was.
        /// </summary>
        public ReleaseAuditActKindEnum Kind { get; set; } = ReleaseAuditActKindEnum.OtherStage;

        /// <summary>
        /// What happened, in a sentence.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// How it ended, or null.
        /// </summary>
        public string? Outcome { get; set; } = null;

        /// <summary>
        /// The person who did it, or null.
        /// </summary>
        public string? PersonId { get; set; } = null;

        /// <summary>
        /// That person's name.
        /// </summary>
        public string? PersonName { get; set; } = null;

        /// <summary>
        /// The employee that did it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// That employee's name at the time.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The employee's revision at the time.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The secret grant it used, or null.
        /// </summary>
        public string? GrantId { get; set; } = null;

        /// <summary>
        /// The name of the secret, never its value.
        /// </summary>
        public string? SecretName { get; set; } = null;

        /// <summary>
        /// The host it ran on: a Harbor, or admiral.
        /// </summary>
        public string? HostId { get; set; } = null;

        /// <summary>
        /// The hash of what was built, pushed or posted, or null.
        /// </summary>
        public string? Hash { get; set; } = null;

        /// <summary>
        /// Where it can be seen, or null.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// The record behind it: an approval, a publish intent, a post, a propagation.
        /// </summary>
        public string? ReferenceId { get; set; } = null;

        /// <summary>
        /// When.
        /// </summary>
        public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;
    }
}
