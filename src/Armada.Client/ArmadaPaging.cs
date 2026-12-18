namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Helpers for walking paged <see cref="EnumerationResult{T}"/> endpoints. Thread-safe (stateless).
    /// </summary>
    public static class ArmadaPaging
    {
        #region Public-Members

        /// <summary>
        /// Default cap on pages read by <see cref="ReadAllAsync{T, TQuery}"/> (100), so a runaway server cannot loop forever.
        /// </summary>
        public const int DefaultMaxPages = 100;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Stream every object of a list by following continuation tokens, reading the next page only after the last one is
        /// consumed. Rows added while the list is read are not repeated.
        /// </summary>
        /// <typeparam name="T">Object type.</typeparam>
        /// <typeparam name="TQuery">Query type.</typeparam>
        /// <param name="query">Filters, order and the first position. Moved along the list while it is read. Without
        /// MaxResults, pages of 1000 are read.</param>
        /// <param name="fetchPage">Fetches the page the query names.</param>
        /// <param name="maxPages">Maximum pages to read (1..10000). Default 100.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The objects.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="query"/> or <paramref name="fetchPage"/> is null.</exception>
        public static async IAsyncEnumerable<T> StreamAsync<T, TQuery>(
            TQuery query,
            Func<TQuery, CancellationToken, Task<EnumerationResult<T>?>> fetchPage,
            int maxPages = DefaultMaxPages,
            [EnumeratorCancellation] CancellationToken token = default) where TQuery : PagedQuery
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (fetchPage == null) throw new ArgumentNullException(nameof(fetchPage));
            int cap = Math.Clamp(maxPages, 1, 10000);
            query.MaxResults ??= CollectionLimits.MaxPageSize;
            for (int page = 1; page <= cap; page++)
            {
                token.ThrowIfCancellationRequested();
                EnumerationResult<T>? result = await fetchPage(query, token).ConfigureAwait(false);
                if (result == null || result.Objects == null) yield break;
                foreach (T item in result.Objects) yield return item;
                if (!query.MoveNext(result)) yield break;
            }
        }

        /// <summary>
        /// Read every object of a list into memory by following continuation tokens.
        /// </summary>
        /// <typeparam name="T">Object type.</typeparam>
        /// <typeparam name="TQuery">Query type.</typeparam>
        /// <param name="query">Filters, order and the first position. Moved along the list while it is read. Without
        /// MaxResults, pages of 1000 are read.</param>
        /// <param name="fetchPage">Fetches the page the query names.</param>
        /// <param name="maxPages">Maximum pages to read (1..10000). Default 100.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>All objects. Never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="query"/> or <paramref name="fetchPage"/> is null.</exception>
        public static async Task<List<T>> ReadAllAsync<T, TQuery>(
            TQuery query,
            Func<TQuery, CancellationToken, Task<EnumerationResult<T>?>> fetchPage,
            int maxPages = DefaultMaxPages,
            CancellationToken token = default) where TQuery : PagedQuery
        {
            List<T> all = new List<T>();
            await foreach (T item in StreamAsync(query, fetchPage, maxPages, token).ConfigureAwait(false)) all.Add(item);
            return all;
        }

        /// <summary>
        /// Read every page of a list and return it as one result, for a picker, a total or an export, which are wrong when
        /// they hold one page. See <see cref="ReadAllAsync{T, TQuery}"/> for the parameters.
        /// </summary>
        /// <typeparam name="T">Object type.</typeparam>
        /// <typeparam name="TQuery">Query type.</typeparam>
        /// <param name="query">Filters and order; null reads the whole list.</param>
        /// <param name="fetchPage">Fetches the page the query names.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>All objects, with their number as the total.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="fetchPage"/> is null.</exception>
        public static async Task<EnumerationResult<T>?> ReadWholeAsync<T, TQuery>(
            TQuery? query,
            Func<TQuery, CancellationToken, Task<EnumerationResult<T>?>> fetchPage,
            CancellationToken token = default) where TQuery : PagedQuery, new()
        {
            List<T> all = await ReadAllAsync(query ?? new TQuery(), fetchPage, DefaultMaxPages, token).ConfigureAwait(false);
            return new EnumerationResult<T> { Objects = all, TotalRecords = all.Count, Skip = 0 };
        }

        /// <summary>
        /// Describe the visible window of a page for paging bars ("Showing 1-25 of 248. Page 1 of 10.").
        /// </summary>
        /// <param name="pageNumber">1-based page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="totalRecords">Total records.</param>
        /// <returns>The window.</returns>
        public static PageWindow Window(int pageNumber, int pageSize, long totalRecords)
        {
            return new PageWindow(pageNumber, pageSize, totalRecords);
        }

        #endregion
    }
}
