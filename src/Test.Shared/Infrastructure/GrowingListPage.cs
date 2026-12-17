namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The part of a page the paging tests compare: ids, totals and the token.
    /// </summary>
    public sealed class GrowingListPage
    {
        /// <summary>
        /// Row ids in list order.
        /// </summary>
        public List<string> Ids { get; private set; } = new List<string>();

        /// <summary>
        /// Rows that match the filter.
        /// </summary>
        public long Total { get; private set; }

        /// <summary>
        /// Token for the next page, or null.
        /// </summary>
        public string? Token { get; private set; }

        /// <summary>
        /// Reduce a result.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="result">Result.</param>
        /// <param name="id">Row id.</param>
        /// <returns>The page.</returns>
        public static GrowingListPage Of<T>(EnumerationResult<T> result, Func<T, string> id)
        {
            return new GrowingListPage { Ids = result.Objects.Select(id).ToList(), Total = result.TotalRecords, Token = result.ContinuationToken };
        }
    }
}
