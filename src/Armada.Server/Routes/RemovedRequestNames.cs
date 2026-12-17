namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using WatsonWebserver.Core;

    /// <summary>
    /// Refuses a request that still uses a name 2.0 removed: the persona names (AG-1.15) and paging by page number (AG-1.19).
    /// Ignoring one would do the wrong thing: a pipeline stage or a mission without an employee goes to the Worker, a filter that
    /// is not read answers everything, and every page number would answer the first page.
    /// </summary>
    internal static class RemovedRequestNames
    {
        private const string _QueryName = "persona";

        private const string _PageNumber = "pageNumber";

        private const string _PageSize = "pageSize";

        // Its PageNumber is GitHub's own page of workflow runs.
        private const string _GitHubPageRoute = "/api/v1/check-runs/sync/github-actions";

        // No list query comes near this size; a larger body is an upload.
        private const int _MaxPagingBodyLength = 1024 * 1024;

        private static readonly IReadOnlyDictionary<string, string> _Members = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [_QueryName] = "persona (query and body field)",
            ["personaName"] = "PipelineStage.PersonaName",
            ["personaOverrides"] = "ProjectProfile.PersonaOverrides",
            ["allowedPersonas"] = "Captain.AllowedPersonas",
            ["preferredPersona"] = "Captain.PreferredPersona"
        };

        /// <summary>
        /// Throw when a JSON body has a removed member at any depth. A body that is not valid JSON passes: the caller reports it.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <exception cref="WebserverException">The body uses a removed name.</exception>
        internal static void EnsureNone(string? body)
        {
            if (String.IsNullOrEmpty(body) || !body.Contains(_QueryName, StringComparison.OrdinalIgnoreCase)) return;
            RetiredSurfaceEntry? found = null;
            try
            {
                Utf8JsonReader reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(body));
                while (found == null && reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.PropertyName && _Members.TryGetValue(reader.GetString() ?? "", out string? name))
                        found = RetiredSurface.Find(RetiredSurfaceKindEnum.Field, name);
                }
            }
            catch (JsonException)
            {
                return;
            }
            if (found == null) return;
            RemovedNotice notice = RemovedNotice.FromEntry(found);
            throw new WebserverException(ApiResultEnum.BadRequest, notice.ToMessage()) { Data = notice };
        }

        /// <summary>
        /// The entry of a removed query parameter that a path carries, if any.
        /// </summary>
        /// <param name="pathWithQuery">Raw path with its query.</param>
        /// <returns>The entry, or null.</returns>
        internal static RetiredSurfaceEntry? FindInQuery(string? pathWithQuery)
        {
            int start = pathWithQuery == null ? -1 : pathWithQuery.IndexOf('?', StringComparison.Ordinal);
            if (start < 0 || !pathWithQuery!.StartsWith("/api/", StringComparison.Ordinal)) return null;
            foreach (string pair in pathWithQuery.Substring(start + 1).Split('&'))
            {
                string name = pair.Split('=')[0];
                if (String.Equals(name, _QueryName, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _Members[_QueryName]);
                RetiredSurfaceEntry? paging = FindPaging(name);
                if (paging != null) return paging;
            }
            return null;
        }

        /// <summary>
        /// The entry of a removed paging member at the top of a request's JSON body, if any. A deeper member belongs to the
        /// request's own data. A body that is not valid JSON passes: the route reports it.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <returns>The entry, or null.</returns>
        internal static RetiredSurfaceEntry? FindPagingInBody(HttpRequestBase request)
        {
            string path = request.Url.RawWithoutQuery ?? String.Empty;
            if (request.Method == HttpMethod.GET || request.ContentLength > _MaxPagingBodyLength || !ArmadaServerRequestHistory.IsTextualContent(request.ContentType)) return null;
            if (!path.StartsWith("/api/", StringComparison.Ordinal) || String.Equals(path.TrimEnd('/'), _GitHubPageRoute, StringComparison.OrdinalIgnoreCase)) return null;
            return FindPagingInBody(request.DataAsString);
        }

        /// <summary>
        /// The entry of a removed paging member at the top of a JSON body, if any.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <returns>The entry, or null.</returns>
        internal static RetiredSurfaceEntry? FindPagingInBody(string? body)
        {
            if (String.IsNullOrEmpty(body)) return null;
            if (!body.Contains(_PageNumber, StringComparison.OrdinalIgnoreCase) && !body.Contains(_PageSize, StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                Utf8JsonReader reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(body));
                while (reader.Read())
                {
                    if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1) continue;
                    RetiredSurfaceEntry? entry = FindPaging(reader.GetString());
                    if (entry != null) return entry;
                }
            }
            catch (JsonException)
            {
                // The route reports it.
            }

            return null;
        }

        private static RetiredSurfaceEntry? FindPaging(string? name)
        {
            if (String.Equals(name, _PageNumber, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _PageNumber);
            if (String.Equals(name, _PageSize, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _PageSize);
            return null;
        }
    }
}
