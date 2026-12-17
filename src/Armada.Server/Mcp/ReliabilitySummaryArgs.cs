namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of get_reliability_summary.
    /// </summary>
    public class ReliabilitySummaryArgs : PagingArgs
    {
        /// <summary>
        /// Tenant filter (global admins only).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Model filter.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// Employee filter.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Vessel filter.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Include battery and evaluation attempts.
        /// </summary>
        public bool? IncludeEvaluation { get; set; } = null;

        /// <summary>
        /// Window start (ISO 8601 UTC).
        /// </summary>
        public string? FromUtc { get; set; } = null;

        /// <summary>
        /// Window end (ISO 8601 UTC).
        /// </summary>
        public string? ToUtc { get; set; } = null;

        /// <summary>
        /// Sort field.
        /// </summary>
        public string? Sort { get; set; } = null;

        /// <summary>
        /// Sort descending.
        /// </summary>
        public bool? Descending { get; set; } = null;
    }
}
