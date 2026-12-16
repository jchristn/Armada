namespace Armada.Onboarding.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A support case.
    /// </summary>
    public class SupportCase
    {
        /// <summary>
        /// Identifier (sup_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account id.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Admiral user id of the person who opened it.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Email of the person who opened it.
        /// </summary>
        public string UserEmail { get; set; } = "";

        /// <summary>
        /// Category.
        /// </summary>
        public SupportCaseCategoryEnum Category { get; set; } = SupportCaseCategoryEnum.Other;

        /// <summary>
        /// Subject.
        /// </summary>
        public string Subject { get; set; } = "";

        /// <summary>
        /// The original description (also the first message).
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Status.
        /// </summary>
        public SupportCaseStatusEnum Status { get; set; } = SupportCaseStatusEnum.Open;

        /// <summary>
        /// Staff email it is assigned to.
        /// </summary>
        public string? AssignedTo { get; set; } = null;

        /// <summary>
        /// Diagnostics the person agreed to attach (JSON text), visible to staff only.
        /// </summary>
        public string? Diagnostics { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Messages (detail only).
        /// </summary>
        public List<SupportMessage>? Messages { get; set; } = null;

        /// <summary>
        /// Attachments (detail only).
        /// </summary>
        public List<SupportAttachment>? Attachments { get; set; } = null;
    }
}
