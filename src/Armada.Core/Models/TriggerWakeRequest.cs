namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a trigger hands the wake scheduler (AG-5.6, AG-5.7): wake this standing order or this employee now, because these
    /// fires arrived. The wake records what fired it.
    /// </summary>
    public class TriggerWakeRequest
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The standing order to wake (sor_ prefix), or null to wake the employee.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// The employee to wake (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The trigger that fired.
        /// </summary>
        public string TriggerId { get; set; } = String.Empty;

        /// <summary>
        /// The fires the wake answers, oldest first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> FireIds { get; set; } = new List<string>();

        /// <summary>
        /// The lineage the fires opened. The wake's turn runs in it.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The person the lineage runs for.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// What arrived, as untrusted content, for the wake's prompt.
        /// </summary>
        public string Digest { get; set; } = String.Empty;
    }
}
