namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of list_model_alerts.
    /// </summary>
    public class ModelAlertListArgs : PagingArgs
    {
        /// <summary>
        /// Open or Resolved, or null for both.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Model profile ID (mdl_ prefix), or null.
        /// </summary>
        public string? ProfileId { get; set; } = null;

        /// <summary>
        /// Employee name, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Whether alerts hidden by Ignore are listed (default true).
        /// </summary>
        public bool? IncludeIgnored { get; set; } = null;
    }
}
