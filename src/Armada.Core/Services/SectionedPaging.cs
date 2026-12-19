namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Pages a view made of several sources, each read in its own order and placed one after the other (for example the
    /// inbox's kinds, or InProgress voyages before Open ones), without loading any source in full. Each source pages
    /// itself (SQL LIMIT/OFFSET with COUNT, or an external API page). A section the page reaches is read once, which gives its
    /// rows and its count; every other section is asked for its count with a one-row page. Thread safe: stateless.
    /// </summary>
    public static class SectionedPaging
    {
        #region Public-Methods

        /// <summary>
        /// Read one page of the sections taken in order.
        /// </summary>
        /// <typeparam name="T">Item type.</typeparam>
        /// <param name="query">Paging query.</param>
        /// <param name="sections">Sections in view order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, with TotalRecords summed over the sections.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<EnumerationResult<T>> PageAsync<T>(PagedQuery query, IList<PagedSection<T>> sections, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (sections == null) throw new ArgumentNullException(nameof(sections));

            long start = query.Offset;
            long end = start + query.Limit;
            List<T> objects = new List<T>();
            long total = 0;
            foreach (PagedSection<T> section in sections)
            {
                token.ThrowIfCancellationRequested();

                // The rows before this section are known by now, so its own window is too.
                long from = Math.Max(start, total) - total;
                long wanted = end - Math.Max(start, total);
                bool reached = wanted > 0 && from <= Int32.MaxValue;
                PagedQuery window = new PagedQuery
                {
                    Skip = reached ? (int)from : 0,
                    MaxResults = reached ? (int)Math.Min(wanted, section.MaxPageSize) : CollectionLimits.MinPageSize
                };
                EnumerationResult<T> read = await section.Fetch(window, token).ConfigureAwait(false);
                long count = Math.Max(0, read.TotalRecords);
                total += count;
                long due = Math.Min(wanted, count - from);
                if (!reached || due <= 0) continue;
                objects.AddRange(read.Objects);

                // A source whose pages are smaller than the window is read further.
                if (due > read.Objects.Count && read.Objects.Count >= window.Limit)
                    objects.AddRange(await ReadWindowAsync(section.Fetch, from + read.Objects.Count, (int)(due - read.Objects.Count), section.MaxPageSize, token).ConfigureAwait(false));
            }

            return EnumerationResult<T>.Create(query, objects, total);
        }

        /// <summary>
        /// Read the items at positions <paramref name="offset"/> to <paramref name="offset"/> + <paramref name="count"/>
        /// of a source that pages itself. Returns fewer items when the source ends first.
        /// </summary>
        /// <typeparam name="T">Item type.</typeparam>
        /// <param name="fetch">Page reader.</param>
        /// <param name="offset">Zero-based position of the first item.</param>
        /// <param name="count">Number of items to read. Minimum 0.</param>
        /// <param name="maxPageSize">Largest page the source accepts. Minimum 1.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items in source order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="fetch"/> is null.</exception>
        public static async Task<List<T>> ReadWindowAsync<T>(PageFetchDelegate<T> fetch, long offset, int count, int maxPageSize, CancellationToken token = default)
        {
            if (fetch == null) throw new ArgumentNullException(nameof(fetch));
            List<T> results = new List<T>();
            while (results.Count < count)
            {
                token.ThrowIfCancellationRequested();
                long position = Math.Max(0, offset) + results.Count;
                if (position > Int32.MaxValue) break;
                PagedQuery page = new PagedQuery { Skip = (int)position, MaxResults = Math.Min(count - results.Count, Math.Max(1, maxPageSize)) };
                EnumerationResult<T> rows = await fetch(page, token).ConfigureAwait(false);
                results.AddRange(rows.Objects);
                if (rows.Objects.Count < page.Limit) break;
            }

            return results;
        }

        #endregion
    }
}
