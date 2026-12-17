namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// The paging members of a reply that holds one page of records beside other facts, and so is not an
    /// <see cref="EnumerationResult{T}"/> itself.
    /// </summary>
    public abstract class PagedReply
    {
        #region Public-Members

        /// <summary>
        /// Most records this page could hold.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Records passed over before this page.
        /// </summary>
        public int? Skip { get; set; } = null;

        /// <summary>
        /// Send this back in the query's ContinuationToken, with the rest of the query unchanged, to read the next page. Null
        /// when no record follows. Opaque: do not read or build one.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        /// <summary>
        /// Number of records across every page.
        /// </summary>
        public long TotalRecords { get; set; } = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take the paging members of a page. The caller puts its records into the reply.
        /// </summary>
        /// <typeparam name="T">Record type.</typeparam>
        /// <param name="page">The page.</param>
        /// <returns>The page's records.</returns>
        /// <exception cref="ArgumentNullException">Thrown when page is null.</exception>
        public List<T> TakePage<T>(EnumerationResult<T> page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            MaxResults = page.MaxResults;
            Skip = page.Skip;
            ContinuationToken = page.ContinuationToken;
            TotalRecords = page.TotalRecords;
            return page.Objects;
        }

        #endregion
    }
}
