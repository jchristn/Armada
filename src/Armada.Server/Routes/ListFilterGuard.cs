namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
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
        /// The names in a raw querystring, decoded.
        /// </summary>
        /// <param name="pathWithQuery">Raw path with its querystring.</param>
        /// <returns>Names, in order.</returns>
        internal static List<string> QueryNames(string? pathWithQuery)
        {
            List<string> names = new List<string>();
            int start = pathWithQuery == null ? -1 : pathWithQuery.IndexOf('?', StringComparison.Ordinal);
            if (start < 0) return names;
            foreach (string pair in pathWithQuery!.Substring(start + 1).Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string name = pair.Split('=')[0].Replace('+', ' ');
                try
                {
                    name = Uri.UnescapeDataString(name);
                }
                catch (UriFormatException)
                {
                    // Kept as sent.
                }

                if (name.Length > 0) names.Add(name);
            }

            return names;
        }

        #endregion
    }
}
