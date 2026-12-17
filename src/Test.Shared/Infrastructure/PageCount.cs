namespace Test.Shared.Infrastructure
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// How many pages of its own size a list has, for tests that read a list to its end by position.
    /// </summary>
    public static class PageCount
    {
        /// <summary>
        /// Count the pages.
        /// </summary>
        /// <typeparam name="T">Record type.</typeparam>
        /// <param name="page">Any page of the list.</param>
        /// <returns>The count; 0 for an empty list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when page is null.</exception>
        public static int Of<T>(EnumerationResult<T> page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            return Of(page.TotalRecords, page.MaxResults);
        }

        /// <summary>
        /// Count the pages of a reply that holds one page beside other facts.
        /// </summary>
        /// <param name="page">Any page of the list.</param>
        /// <returns>The count; 0 for an empty list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when page is null.</exception>
        public static int Of(PagedReply page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            return Of(page.TotalRecords, page.MaxResults);
        }

        /// <summary>
        /// Count the pages.
        /// </summary>
        /// <param name="totalRecords">Records in the list.</param>
        /// <param name="maxResults">Records in a page.</param>
        /// <returns>The count; 0 for an empty list.</returns>
        public static int Of(long totalRecords, int? maxResults)
        {
            return (int)Math.Ceiling(totalRecords / (double)Math.Max(1, maxResults ?? 0));
        }
    }
}
