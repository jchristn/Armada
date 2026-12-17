namespace Armada.Tui.Widgets
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// What an <see cref="ArmadaGrid{T}"/> asks its loader for: one page with an optional server sort.
    /// </summary>
    public class GridQuery
    {
        #region Public-Members

        /// <summary>
        /// 1-based page number.
        /// </summary>
        public int PageNumber { get; set; } = 1;

        /// <summary>
        /// Page size.
        /// </summary>
        public int PageSize { get; set; } = 25;

        /// <summary>
        /// The page as server paging: MaxResults rows after Skip rows.
        /// </summary>
        public PagedQuery Paging
        {
            get { return new PagedQuery { MaxResults = PageSize, Skip = (int)Math.Min(Int32.MaxValue, (Math.Max(1, PageNumber) - 1L) * Math.Max(1, PageSize)) }; }
        }

        /// <summary>
        /// Sort field, or null for the server default.
        /// </summary>
        public string? SortKey { get; set; } = null;

        /// <summary>
        /// Sort descending.
        /// </summary>
        public bool SortDescending { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public GridQuery()
        {
        }

        #endregion
    }
}
