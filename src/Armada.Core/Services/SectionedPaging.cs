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
    /// itself (SQL LIMIT/OFFSET with COUNT, or an external API page); a page of the view reads each source's count with
    /// a one-row page and then at most two pages from each source it overlaps. Thread safe: stateless.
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

            long[] counts = new long[sections.Count];
            long total = 0;
            for (int i = 0; i < sections.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                EnumerationResult<T> probe = await sections[i].Fetch(new PagedQuery { MaxResults = CollectionLimits.MinPageSize }, token).ConfigureAwait(false);
                counts[i] = Math.Max(0, probe.TotalRecords);
                total += counts[i];
            }

            long start = query.Offset;
            long end = start + query.Limit;
            List<T> objects = new List<T>();
            long running = 0;
            for (int i = 0; i < sections.Count && running < end; i++)
            {
                long sectionStart = running;
                long sectionEnd = running + counts[i];
                running = sectionEnd;
                long from = Math.Max(start, sectionStart);
                long to = Math.Min(end, sectionEnd);
                if (to <= from) continue;
                List<T> rows = await ReadWindowAsync(sections[i].Fetch, from - sectionStart, (int)(to - from), sections[i].MaxPageSize, token).ConfigureAwait(false);
                objects.AddRange(rows);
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
