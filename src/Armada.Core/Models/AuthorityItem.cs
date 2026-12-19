namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One authority of an employee: a kind, where it reaches, its limits, who granted it and until when.
    /// </summary>
    public class AuthorityItem
    {
        /// <summary>
        /// Item id (aui_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AuthorityItemIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee that holds it.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// What it allows.
        /// </summary>
        public AuthorityKindEnum Kind { get; set; } = AuthorityKindEnum.Dispatch;

        /// <summary>
        /// Where it reaches.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> Scopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Whether the employee may pass it down to one below it.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// How many pieces of work it may have running at once, or null for no limit. For Dispatch.
        /// </summary>
        public int? ParallelLimit { get; set; } = null;

        /// <summary>
        /// How many employees may stand below the employee, or null for no limit. For Hire.
        /// </summary>
        public int? HeadcountLimit { get; set; } = null;

        /// <summary>
        /// How many levels may stand below the employee, or null for no limit. For Hire.
        /// </summary>
        public int? DepthLimit { get; set; } = null;

        /// <summary>
        /// How many retunes the employee may make under the item in RetunePeriodHours, or null for no limit. For Retune.
        /// </summary>
        public int? RetuneLimit { get; set; } = null;

        /// <summary>
        /// The period RetuneLimit counts over, in hours. Default 24. For Retune.
        /// </summary>
        public int? RetunePeriodHours { get; set; } = null;

        /// <summary>
        /// Whether every retune under the item must be tried (a trial or a shadow run) before it is adopted. For Retune.
        /// </summary>
        public bool TrialRequired { get; set; } = false;

        /// <summary>
        /// Whether a run that has read text from outside may still use it without asking (AG-8.18). For PostOutward. Off, such a
        /// post is proposed to a person first.
        /// </summary>
        public bool AfterUntrusted { get; set; } = false;

        /// <summary>
        /// Most posts to one channel in an hour, or null for the server's own limit alone (AG-8.18). For PostOutward.
        /// </summary>
        public int? RatePerHour { get; set; } = null;

        /// <summary>
        /// Person whose right the item rests on. An item passed down keeps the person of the item it came from.
        /// </summary>
        public string? GrantedByUserId { get; set; } = null;

        /// <summary>
        /// Manager that passed the item down, or null when a person granted it.
        /// </summary>
        public string? GrantedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Item it was passed down from, or null.
        /// </summary>
        public string? SourceItemId { get; set; } = null;

        /// <summary>
        /// Why it was granted.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// When it ends (UTC), or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When it was revoked (UTC), or null.
        /// </summary>
        public DateTime? RevokedUtc { get; set; } = null;

        /// <summary>
        /// Person who revoked it, or null.
        /// </summary>
        public string? RevokedByUserId { get; set; } = null;

        /// <summary>
        /// When Armada told the owner that the item stopped with its grantor's right (UTC), or null.
        /// </summary>
        public DateTime? StoppedNoticeUtc { get; set; } = null;

        /// <summary>
        /// Whether it applies now. Read only.
        /// </summary>
        public AuthorityItemStateEnum State { get; set; } = AuthorityItemStateEnum.Active;

        /// <summary>
        /// When it was granted (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The proposal whose "approve and allow from now on" created the item, or null. Filled when a page of an
        /// employee's authority is read; not stored on the item.
        /// </summary>
        public string? FromProposalId { get; set; } = null;

        /// <summary>
        /// When an act of the employee last went ahead on the item (UTC), or null when none has. Filled when a page of an
        /// employee's authority is read; not stored on the item.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;
    }
}
