namespace Armada.Client.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Paging and filter parameters for the list endpoints that take paging and free-form filters on the query string
    /// (the dashboard's <c>buildQuery</c>). With no paging member set, none is sent and the server default applies.
    /// </summary>
    public class ArmadaPageQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Additional query-string filters (for example <c>status</c>, <c>vesselId</c>, <c>order</c>). Empty values are
        /// skipped. Never null.
        /// </summary>
        public Dictionary<string, string> Filters
        {
            get { return _Filters; }
            set { _Filters = value ?? new Dictionary<string, string>(); }
        }

        #endregion

        #region Private-Members

        private Dictionary<string, string> _Filters = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with no paging or filters.
        /// </summary>
        public ArmadaPageQuery()
        {
        }

        /// <summary>
        /// Instantiate for the first rows of a list.
        /// </summary>
        /// <param name="maxResults">Records to return, clamped to 1..1000.</param>
        public ArmadaPageQuery(int maxResults)
        {
            MaxResults = maxResults;
        }

        /// <summary>
        /// Instantiate with the paging of another query.
        /// </summary>
        /// <param name="paging">Query whose paging members are copied.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="paging"/> is null.</exception>
        public ArmadaPageQuery(PagedQuery paging)
        {
            CopyPagingFrom(paging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add or replace a filter and return this instance for chaining.
        /// </summary>
        /// <param name="key">Filter name.</param>
        /// <param name="value">Filter value; null or empty removes the filter.</param>
        /// <returns>This instance.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null or empty.</exception>
        public ArmadaPageQuery With(string key, string? value)
        {
            if (String.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key));
            if (String.IsNullOrEmpty(value)) _Filters.Remove(key);
            else _Filters[key] = value;
            return this;
        }

        #endregion
    }
}
