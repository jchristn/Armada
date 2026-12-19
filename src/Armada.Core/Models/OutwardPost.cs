namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A post that an employee or a person made through Armada where outsiders read (AG-8.18).
    /// </summary>
    public class OutwardPost
    {
        /// <summary>
        /// Unique identifier (prefix: owp_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.OutwardPostIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// What it is.
        /// </summary>
        public OutwardPostKindEnum Kind { get; set; } = OutwardPostKindEnum.IssueComment;

        /// <summary>
        /// The channel, as an authority names it: github:owner/repository/issues, for example.
        /// </summary>
        public string Channel { get; set; } = "";

        /// <summary>
        /// The issue, pull request, discussion or tag in that channel.
        /// </summary>
        public string Target { get; set; } = "";

        /// <summary>
        /// The vessel whose token was used.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The release it was made for, or null.
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// The text as it was sent: after the redactor and with the footer.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// SHA-256 of that text.
        /// </summary>
        public string TextHash { get; set; } = "";

        /// <summary>
        /// Whether the redactor took something out.
        /// </summary>
        public bool Redacted { get; set; } = false;

        /// <summary>
        /// What became of it.
        /// </summary>
        public OutwardPostStateEnum State { get; set; } = OutwardPostStateEnum.Sending;

        /// <summary>
        /// Link to the post, or null.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Why it failed, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The employee that posted, or null for a person.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// That employee's name.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// That employee's revision at the time.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The root of that employee's tree at the time.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// The person who posted or approved the post, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The mission it was made in, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The conversation it was made in, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Whether the run had read text from outside before it posted.
        /// </summary>
        public bool AfterUntrusted { get; set; } = false;

        /// <summary>
        /// When it was sent.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the other side answered, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
