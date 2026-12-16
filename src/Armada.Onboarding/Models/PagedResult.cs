namespace Armada.Onboarding.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// One page of results.
    /// </summary>
    public class PagedResult<T>
    {
        /// <summary>
        /// Page number (1-based).
        /// </summary>
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Page size.
        /// </summary>
        public int PageSize { get; set; } = 25;

        /// <summary>
        /// Total records.
        /// </summary>
        public long TotalRecords { get; set; } = 0;

        /// <summary>
        /// Total pages.
        /// </summary>
        public int TotalPages { get; set; } = 0;

        /// <summary>
        /// Rows.
        /// </summary>
        public List<T> Objects { get; set; } = new List<T>();
    }
}
