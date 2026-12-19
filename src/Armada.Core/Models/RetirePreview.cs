namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What retiring an employee would do. It stops new work, closes the inbox with a notice to the senders, withdraws its Agent
    /// Card, moves its direct reports to the successor and keeps every record.
    /// </summary>
    public class RetirePreview
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Employee name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Who takes the direct reports.
        /// </summary>
        public string? SuccessorId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? SuccessorName { get; set; } = null;

        /// <summary>
        /// Direct reports that move to the successor.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxDirectReports)]
        public List<OrganizationMember> DirectReports { get; set; } = new List<OrganizationMember>();

        /// <summary>
        /// Missions and turns that are not finished, and inbox items still open.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "Open items read with a limit")]
        public List<OpenWorkItem> OpenWork { get; set; } = new List<OpenWorkItem>();

        /// <summary>
        /// Ids of the standing orders it holds (sor_ prefix), whatever their state. They stop waking it once it is retired.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "The first page of its orders, newest first")]
        public List<string> StandingOrders { get; set; } = new List<string>();

        /// <summary>
        /// Secret grants it holds. Empty until secret grants exist (Phase 4).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> SecretGrants { get; set; } = new List<string>();

        /// <summary>
        /// Authority items it holds, which stop with it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "Authority items the employee holds")]
        public List<AuthorityChange> Authority { get; set; } = new List<AuthorityChange>();

        /// <summary>
        /// Why it would be refused. Empty when it is allowed.
        /// </summary>
        [CollectionBound(16, Reason = "One per rule a retirement breaks")]
        public List<OrganizationRefusal> Refusals { get; set; } = new List<OrganizationRefusal>();
    }
}
