namespace Armada.Server.Mcp
{
    using Armada.Core.Services;

    /// <summary>
    /// JSON schemas of the paging arguments every list tool takes, described in one place.
    /// </summary>
    public static class McpPagingSchema
    {
        #region Public-Members

        /// <summary>
        /// Schema of skip.
        /// </summary>
        public static object Skip { get; } = new { type = "integer", description = "Records to pass over from the start of the list (default 0). Not with continuationToken." };

        /// <summary>
        /// Schema of continuationToken.
        /// </summary>
        public static object ContinuationToken { get; } = new { type = "string", description = "ContinuationToken of the previous reply, to read the page after it. Keep every filter and the order the same." };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Schema of maxResults.
        /// </summary>
        /// <param name="defaultPageSize">Records in a page when the caller names no number.</param>
        /// <param name="maxPageSize">Most records in a page.</param>
        /// <returns>The schema.</returns>
        public static object MaxResults(int defaultPageSize = CollectionLimits.DefaultPageSize, int maxPageSize = CollectionLimits.MaxPageSize)
        {
            return new { type = "integer", description = "Most records to return (default " + defaultPageSize + ", at most " + maxPageSize + "; a larger number gets that)." };
        }

        #endregion
    }
}
