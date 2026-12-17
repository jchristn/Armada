namespace Armada.Server.Mcp
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// MCP arguments for reading one page of a planning or refinement session transcript.
    /// </summary>
    public class SessionMessagesArgs : PagingArgs
    {
        /// <summary>
        /// Session identifier (psn_ or ors_ prefix).
        /// </summary>
        public string SessionId { get; set; } = String.Empty;

        /// <summary>
        /// CreatedDescending (newest first, the default) or CreatedAscending (oldest first).
        /// </summary>
        public string? Order { get; set; } = null;

        /// <summary>
        /// Build the paging query.
        /// </summary>
        /// <returns>The query.</returns>
        public EnumerationQuery ToQuery()
        {
            EnumerationQuery query = new EnumerationQuery();
            ApplyTo(query);
            if (!String.IsNullOrWhiteSpace(Order) && Enum.TryParse<EnumerationOrderEnum>(Order, true, out EnumerationOrderEnum order)) query.Order = order;
            return query;
        }
    }
}
