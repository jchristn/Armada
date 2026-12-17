namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using Armada.Core.Services;

    /// <summary>
    /// Paginated result wrapper for enumeration queries.
    /// </summary>
    /// <typeparam name="T">Entity type.</typeparam>
    public class EnumerationResult<T>
    {
        #region Public-Members

        /// <summary>
        /// Whether the operation succeeded.
        /// </summary>
        public bool Success { get; set; } = true;

        /// <summary>
        /// Most records this page could hold.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Records passed over before this page, or null when a continuation token placed it.
        /// </summary>
        public int? Skip { get; set; } = null;

        /// <summary>
        /// Send this back in the query's ContinuationToken, with the same filter and order, to read the next page. Null when no
        /// record follows. Opaque: do not read or build one.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        /// <summary>
        /// Total number of records matching the query.
        /// </summary>
        public long TotalRecords { get; set; }

        /// <summary>
        /// The result objects for this page.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page")]
        public List<T> Objects { get; set; } = new List<T>();

        /// <summary>
        /// Query execution time in milliseconds.
        /// </summary>
        public double TotalMs { get; set; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public EnumerationResult()
        {
        }

        /// <summary>
        /// Create an EnumerationResult from query parameters, data, and total count, for a list cut with the query's Offset and
        /// Limit. Carries a continuation token when more records follow.
        /// </summary>
        /// <param name="query">The enumeration query.</param>
        /// <param name="data">Result objects for this page.</param>
        /// <param name="totalCount">Total number of matching records.</param>
        /// <returns>Populated EnumerationResult.</returns>
        /// <exception cref="PagingException">Thrown when the query's paging members cannot be used with this list.</exception>
        public static EnumerationResult<T> Create(PagedQuery query, List<T> data, long totalCount)
        {
            PagingWindow window = PagingWindow.Of(query);
            int offset = query.Offset;
            if (query.ListName == null)
            {
                if (window.Token != null && window.Token.List != typeof(T).Name) throw PagingException.MismatchedToken();
                query.ListName = typeof(T).Name;
            }

            long next = (long)offset + window.Size;
            string? token = next < totalCount && next <= Int32.MaxValue
                ? new ContinuationToken { List = query.ListName, Binding = QueryBinding.Of(query), Offset = (int)next, Clock = query.ClockTicks }.Encode()
                : null;
            EnumerationResult<T> result = FromWindow(window, data, totalCount, token);
            result.Skip = offset;
            return result;
        }

        /// <summary>
        /// Create a result for records mapped from another page. The paging members, the token and the totals stay.
        /// </summary>
        /// <typeparam name="TSource">Record type of the source page.</typeparam>
        /// <param name="source">Page the records come from.</param>
        /// <param name="data">Mapped records.</param>
        /// <returns>Populated EnumerationResult.</returns>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public static EnumerationResult<T> Mapped<TSource>(EnumerationResult<TSource> source, List<T> data)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return new EnumerationResult<T>
            {
                MaxResults = source.MaxResults,
                Skip = source.Skip,
                ContinuationToken = source.ContinuationToken,
                TotalRecords = source.TotalRecords,
                Objects = data ?? new List<T>()
            };
        }

        internal static EnumerationResult<T> FromWindow(PagingWindow window, List<T> data, long totalCount, string? token)
        {
            return new EnumerationResult<T>
            {
                MaxResults = window.Size,
                Skip = window.Token != null ? null : window.Offset,
                ContinuationToken = token,
                TotalRecords = totalCount,
                Objects = data ?? new List<T>()
            };
        }

        /// <summary>
        /// Take the records and paging members of another page, for a derived result that holds further facts.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <exception cref="ArgumentNullException">Thrown when page is null.</exception>
        public void TakePage(EnumerationResult<T> page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            MaxResults = page.MaxResults;
            Skip = page.Skip;
            ContinuationToken = page.ContinuationToken;
            TotalRecords = page.TotalRecords;
            Objects = page.Objects;
        }

        /// <summary>
        /// Page an in-memory list the way the query asks.
        /// </summary>
        /// <param name="query">The enumeration query.</param>
        /// <param name="all">Every matching record, already filtered and ordered.</param>
        /// <returns>The requested page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        public static EnumerationResult<T> Page(PagedQuery query, List<T> all)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<T> source = all ?? new List<T>();
            List<T> page = source.Skip(query.Offset).Take(query.Limit).ToList();
            return Create(query, page, source.Count);
        }

        #endregion
    }
}
