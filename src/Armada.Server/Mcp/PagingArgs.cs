namespace Armada.Server.Mcp
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The paging arguments every list tool takes.
    /// </summary>
    public class PagingArgs
    {
        #region Public-Members

        /// <summary>
        /// Most records to return.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Records to pass over.
        /// </summary>
        public int? Skip { get; set; } = null;

        /// <summary>
        /// ContinuationToken of the previous page.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Put the paging arguments into a query.
        /// </summary>
        /// <typeparam name="T">Query type.</typeparam>
        /// <param name="query">Query.</param>
        /// <param name="defaultPageSize">Page size when the caller names none, or null to keep that of the query.</param>
        /// <returns>The same query.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        public T ApplyTo<T>(T query, int? defaultPageSize = null) where T : PagedQuery
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (defaultPageSize.HasValue) query.SetDefaultPageSize(defaultPageSize.Value);
            query.MaxResults = MaxResults;
            query.Skip = Skip;
            query.ContinuationToken = ContinuationToken;
            return query;
        }

        #endregion
    }
}
