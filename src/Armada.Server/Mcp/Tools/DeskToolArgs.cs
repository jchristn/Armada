namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of the inbox and report tools.
    /// </summary>
    internal sealed class DeskToolArgs
    {
        /// <summary>
        /// Employee whose inbox is read (id or name); a run reads its own when it is left out.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Item to acknowledge (eib_ prefix).
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Report to read (rpt_ prefix).
        /// </summary>
        public string? ReportId { get; set; } = null;

        /// <summary>
        /// Items in this state; open ones when it is left out.
        /// </summary>
        public InboxItemStateEnum? State { get; set; } = null;

        /// <summary>
        /// Items of this kind.
        /// </summary>
        public InboxItemKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Items of this urgency.
        /// </summary>
        public InboxUrgencyEnum? Urgency { get; set; } = null;

        /// <summary>
        /// Page size, 1 to 100.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Items to skip.
        /// </summary>
        public int? Skip { get; set; } = null;

        /// <summary>
        /// Token of the next page, from the page before.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;
    }
}
