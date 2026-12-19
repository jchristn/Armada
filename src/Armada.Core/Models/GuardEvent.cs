namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One trip of a guard.
    /// </summary>
    public class GuardEvent
    {
        /// <summary>
        /// Guard event id (gev_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.GuardEventIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.LineageWork;

        /// <summary>
        /// What it did.
        /// </summary>
        public GuardActionEnum Action { get; set; } = GuardActionEnum.Refuse;

        /// <summary>
        /// Lineage that tripped it, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Root of that lineage, or null.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Executive of the organization that tripped it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Freeze it placed, or null.
        /// </summary>
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// The budget that tripped (bdg_), or null for every other guard.
        /// </summary>
        public string? BudgetId { get; set; } = null;

        /// <summary>
        /// The limit in force. A budget in US dollars is in cents, and one in allowance is in whole percent.
        /// </summary>
        public long Limit { get; set; } = 0;

        /// <summary>
        /// How much was used.
        /// </summary>
        public long Used { get; set; } = 0;

        /// <summary>
        /// What happened, in a sentence.
        /// </summary>
        public string Detail { get; set; } = "";

        /// <summary>
        /// What the act was about (a thread, a finding, a peer), or null.
        /// </summary>
        public string? Subject { get; set; } = null;

        /// <summary>
        /// The other employee of a pair, or null.
        /// </summary>
        public string? OtherEmployeeId { get; set; } = null;

        /// <summary>
        /// The escalation it raised, or null.
        /// </summary>
        public string? EscalationId { get; set; } = null;

        /// <summary>
        /// The acts that led to it, oldest first: the lineages from the root down, then the newest missions and turns. At most 25.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The newest acts, capped by GuardChain")]
        public List<GuardAct> Chain { get; set; } = new List<GuardAct>();

        /// <summary>
        /// When it tripped (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
