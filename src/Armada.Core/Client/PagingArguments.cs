namespace Armada.Core.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Models;

    /// <summary>
    /// The paging arguments a client sends for a query: maxResults, then either continuationToken or skip. Thread-safe (stateless).
    /// </summary>
    public static class PagingArguments
    {
        #region Public-Methods

        /// <summary>
        /// The arguments as names and values, in querystring spelling.
        /// </summary>
        /// <param name="query">Paging, or null to send none.</param>
        /// <returns>Arguments that have a value. Never null.</returns>
        public static List<KeyValuePair<string, string?>> Of(PagedQuery? query)
        {
            List<KeyValuePair<string, string?>> arguments = new List<KeyValuePair<string, string?>>();
            if (query == null) return arguments;
            arguments.Add(new KeyValuePair<string, string?>("maxResults", query.Limit.ToString(CultureInfo.InvariantCulture)));
            if (query.Skip > 0) arguments.Add(new KeyValuePair<string, string?>("skip", query.Skip.Value.ToString(CultureInfo.InvariantCulture)));
            if (!String.IsNullOrEmpty(query.ContinuationToken)) arguments.Add(new KeyValuePair<string, string?>("continuationToken", query.ContinuationToken));
            return arguments;
        }

        /// <summary>
        /// The arguments as <c>name=value</c> parts of a querystring, escaped.
        /// </summary>
        /// <param name="query">Paging, or null to send none.</param>
        /// <returns>Parts to join with an ampersand. Never null.</returns>
        public static List<string> Parts(PagedQuery? query)
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, string?> argument in Of(query)) parts.Add(argument.Key + "=" + Uri.EscapeDataString(argument.Value!));
            return parts;
        }

        /// <summary>
        /// The arguments as a whole querystring, with the leading question mark.
        /// </summary>
        /// <param name="query">Paging, or null to send none.</param>
        /// <returns>The querystring, or an empty string.</returns>
        public static string Querystring(PagedQuery? query)
        {
            return query == null ? String.Empty : "?" + String.Join("&", Parts(query));
        }

        #endregion
    }
}
