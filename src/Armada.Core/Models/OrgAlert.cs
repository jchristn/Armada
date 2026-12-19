namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Something about an organization its owners should know, raised and cleared by <see cref="Services.OrgAlertService"/> as the
    /// condition begins and ends (AG-9.11). One row per condition and what it is about.
    /// </summary>
    public class OrgAlert
    {
        /// <summary>
        /// Id (oal_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.OrgAlertIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Condition.
        /// </summary>
        public OrgAlertRuleEnum Rule { get; set; } = OrgAlertRuleEnum.EscalationWaiting;

        /// <summary>
        /// Whether the condition holds.
        /// </summary>
        public OrgAlertStatusEnum Status { get; set; } = OrgAlertStatusEnum.Open;

        /// <summary>
        /// Employee it is about, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Root of the employee's organization, or null.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Escalation that waits, or null.
        /// </summary>
        public string? EscalationId { get; set; } = null;

        /// <summary>
        /// Lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Guard that tripped, or null.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// The count now: hours waited, missions that passed the first time, direct reports, or trips.
        /// </summary>
        public long Numerator { get; set; } = 0;

        /// <summary>
        /// What it is counted against: missions verified, the span limit, or the trips that raise the alert. 0 for none.
        /// </summary>
        public long Denominator { get; set; } = 0;

        /// <summary>
        /// The count of the period before, for a rate. 0 for none.
        /// </summary>
        public long PreviousNumerator { get; set; } = 0;

        /// <summary>
        /// The denominator of the period before, for a rate. 0 for none.
        /// </summary>
        public long PreviousDenominator { get; set; } = 0;

        /// <summary>
        /// When it was last raised.
        /// </summary>
        public DateTime RaisedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the condition ended, or null.
        /// </summary>
        public DateTime? ResolvedUtc { get; set; } = null;

        /// <summary>
        /// When it was first raised.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// What makes two alerts the same one.
        /// </summary>
        /// <returns>The key.</returns>
        public string Key()
        {
            return TenantId + "\n" + Rule + "\n" + (EscalationId ?? EmployeeId ?? String.Empty) + "\n" + (Guard?.ToString() ?? String.Empty);
        }
    }
}
