namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.ApiSurface;

    /// <summary>
    /// Refuses a list request that names a filter its list does not declare in <see cref="ListFilterCatalog"/>. It runs for
    /// every REST request before the route, and so for every WebSocket command, which the Admiral sends through the same
    /// pipeline.
    /// </summary>
    internal static class ListFilterGuard
    {
        #region Internal-Methods

        /// <summary>
        /// The refusal for one request, or null.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">The template of the route the request reaches.</param>
        /// <param name="pathWithQuery">Raw path with its querystring.</param>
        /// <param name="body">Body, read only for POST.</param>
        /// <param name="options">Options the routes read bodies with.</param>
        /// <returns>Notice, or null.</returns>
        internal static UnknownFilterNotice? Check(string method, string template, string? pathWithQuery, Func<string?> body, JsonSerializerOptions options)
        {
            ListDeclaration? list = ListFilterCatalog.Find(method, template);
            if (list == null) return null;
            bool post = String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
            return ListFilterCheck.Find(list, method, QueryNames(pathWithQuery), post ? body() : null, options);
        }

        /// <summary>
        /// The refusal of a filter whose value the list cannot read, or null.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">The template of the route the request reaches.</param>
        /// <param name="pathWithQuery">Raw path with its querystring.</param>
        /// <param name="body">Body, read only for POST.</param>
        /// <returns>Notice, or null.</returns>
        internal static InvalidFilterNotice? CheckValues(string method, string template, string? pathWithQuery, Func<string?> body)
        {
            ListDeclaration? list = ListFilterCatalog.Find(method, template);
            if (list == null) return null;
            bool post = String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
            return ListValueCheck.Find(list, QueryPairs(pathWithQuery), post ? body() : null);
        }

        /// <summary>
        /// The names in a raw querystring, decoded.
        /// </summary>
        /// <param name="pathWithQuery">Raw path with its querystring.</param>
        /// <returns>Names, in order.</returns>
        internal static List<string> QueryNames(string? pathWithQuery)
        {
            return QueryPairs(pathWithQuery).Select(p => p.Key).ToList();
        }

        #endregion

        #region Private-Methods

        private static List<KeyValuePair<string, string>> QueryPairs(string? pathWithQuery)
        {
            List<KeyValuePair<string, string>> pairs = new List<KeyValuePair<string, string>>();
            int start = pathWithQuery == null ? -1 : pathWithQuery.IndexOf('?', StringComparison.Ordinal);
            if (start < 0) return pairs;
            foreach (string pair in pathWithQuery!.Substring(start + 1).Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split('=', 2);
                string name = Uri.UnescapeDataString(parts[0].Replace('+', ' '));
                if (name.Length > 0) pairs.Add(new KeyValuePair<string, string>(name, parts.Length < 2 ? String.Empty : Uri.UnescapeDataString(parts[1].Replace('+', ' '))));
            }

            return pairs;
        }

        #endregion
    }
}
