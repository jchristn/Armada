namespace Armada.Core.Models
{
    /// <summary>
    /// A message, consult, finding or answer that one employee sent another about something.
    /// </summary>
    public class GuardExchange
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Who sends.
        /// </summary>
        public string FromEmployeeId { get; set; } = "";

        /// <summary>
        /// Who receives.
        /// </summary>
        public string ToEmployeeId { get; set; } = "";

        /// <summary>
        /// What it is about, the same string each time: a finding id, a mission id, a thread id.
        /// </summary>
        public string Subject { get; set; } = "";

        /// <summary>
        /// The lineage, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The message thread, or null.
        /// </summary>
        public string? ThreadId { get; set; } = null;
    }
}
