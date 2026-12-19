namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using WatsonWebserver.Core;

    /// <summary>
    /// Refuses a request that still uses a name 2.0 removed: the persona names (AG-1.15), paging by page number (AG-1.19) and
    /// the thread of 1.x, which is a conversation (AG-2.32).
    /// Ignoring one would do the wrong thing: a pipeline stage or a mission without an employee goes to the Worker, a filter that
    /// is not read answers everything, and every page number would answer the first page.
    /// </summary>
    internal static class RemovedRequestNames
    {
        private const string _QueryName = "persona";

        private const string _AutoApprove = "autoApprove";

        private const string _Permissions = "permissions";

        private static readonly HashSet<string> _PermissionSettings = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "askDefaultPolicy", "promptTimeoutSeconds", "timeoutDecision" };

        private const string _PageNumber = "pageNumber";

        private const string _PageSize = "pageSize";

        private const string _ThreadId = "threadId";

        // Its PageNumber is GitHub's own page of workflow runs.
        private const string _GitHubPageRoute = "/api/v1/check-runs/sync/github-actions";

        // No list query comes near this size; a larger body is an upload.
        private const int _MaxBodyLength = 1024 * 1024;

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
        /// Throw when the body of a vessel still has the auto-approve switch.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <param name="entry">The field in <see cref="RetiredSurface"/>.</param>
        /// <exception cref="WebserverException">The body has the switch.</exception>
        internal static void EnsureNoAutoApprove(string? body, string entry)
        {
            if (String.IsNullOrEmpty(body) || !body.Contains(_AutoApprove, StringComparison.OrdinalIgnoreCase)) return;
            Dictionary<string, JsonElement>? values;
            try
            {
                values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(body);
            }
            catch (JsonException)
            {
                return;
            }
            if (values == null || !values.Any(v => String.Equals(v.Key, _AutoApprove, StringComparison.OrdinalIgnoreCase) && v.Value.ValueKind != JsonValueKind.Null)) return;
            RemovedNotice notice = RemovedNotice.FromEntry(RetiredSurface.Find(RetiredSurfaceKindEnum.Field, entry)!);
            throw new WebserverException(ApiResultEnum.BadRequest, notice.ToMessage()) { Data = notice };
        }

        /// <summary>
        /// Throw when the body of a workflow profile still lists the inputs of 1.x. Ignoring them would save a profile that needs nothing.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <exception cref="WebserverException">The body has them.</exception>
        internal static void EnsureNoRequiredSecrets(string? body)
        {
            const string name = "RequiredSecrets";
            if (String.IsNullOrEmpty(body) || !body.Contains(name, StringComparison.OrdinalIgnoreCase)) return;
            Dictionary<string, JsonElement>? values;
            try
            {
                values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(body);
            }
            catch (JsonException)
            {
                return;
            }

            // A 1.x client sends the empty list with every profile. That says nothing and is let through.
            if (values == null || !values.Any(v => String.Equals(v.Key, name, StringComparison.OrdinalIgnoreCase) && v.Value.ValueKind == JsonValueKind.Array && v.Value.GetArrayLength() > 0)) return;
            RemovedNotice notice = RemovedNotice.FromEntry(RetiredSurface.Find(RetiredSurfaceKindEnum.Field, "WorkflowProfile.RequiredSecrets")!);
            throw new WebserverException(ApiResultEnum.BadRequest, notice.ToMessage()) { Data = notice };
        }

        /// <summary>
        /// Throw when a settings body names a member of Permissions that 2.0.0 removed. The group is replaced whole, so ignoring
        /// the name would put the default in the place of the policy the caller meant.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <exception cref="WebserverException">The body uses a removed name.</exception>
        internal static void EnsureNoPermissionSettings(string? body)
        {
            if (String.IsNullOrEmpty(body) || !body.Contains(_Permissions, StringComparison.OrdinalIgnoreCase)) return;
            RetiredSurfaceEntry? found = null;
            try
            {
                Dictionary<string, JsonElement>? values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(body);
                if (values == null) return;
                foreach (KeyValuePair<string, JsonElement> value in values)
                {
                    if (!String.Equals(value.Key, _Permissions, StringComparison.OrdinalIgnoreCase) || value.Value.ValueKind != JsonValueKind.Object) continue;
                    Dictionary<string, JsonElement> members = value.Value.Deserialize<Dictionary<string, JsonElement>>()!;
                    string? name = members.Keys.FirstOrDefault(k => _PermissionSettings.Contains(k));
                    if (name != null) found = RetiredSurface.Find(RetiredSurfaceKindEnum.Setting, _Permissions + "." + Char.ToLowerInvariant(name[0]) + name.Substring(1));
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
                RetiredSurfaceEntry? entry = FindTopLevel(name);
                if (entry != null) return entry;
            }
            return null;
        }

        /// <summary>
        /// The entry of a removed member at the top of a request's JSON body, if any. A deeper member belongs to the
        /// request's own data. A body that is not valid JSON passes: the route reports it.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <returns>The entry, or null.</returns>
        internal static RetiredSurfaceEntry? FindInBody(HttpRequestBase request)
        {
            string path = request.Url.RawWithoutQuery ?? String.Empty;
            if (request.Method == HttpMethod.GET || request.ContentLength > _MaxBodyLength || !ArmadaServerRequestHistory.IsTextualContent(request.ContentType)) return null;
            if (!path.StartsWith("/api/", StringComparison.Ordinal) || String.Equals(path.TrimEnd('/'), _GitHubPageRoute, StringComparison.OrdinalIgnoreCase)) return null;
            return FindInBody(request.DataAsString);
        }

        /// <summary>
        /// The entry of a removed member at the top of a JSON body, if any.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <returns>The entry, or null.</returns>
        internal static RetiredSurfaceEntry? FindInBody(string? body)
        {
            if (String.IsNullOrEmpty(body)) return null;
            if (!body.Contains(_PageNumber, StringComparison.OrdinalIgnoreCase) && !body.Contains(_PageSize, StringComparison.OrdinalIgnoreCase)
                && !body.Contains(_ThreadId, StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                Utf8JsonReader reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(body));
                while (reader.Read())
                {
                    if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1) continue;
                    RetiredSurfaceEntry? entry = FindTopLevel(reader.GetString());
                    if (entry != null) return entry;
                }
            }
            catch (JsonException)
            {
                // The route reports it.
            }

            return null;
        }

        private static RetiredSurfaceEntry? FindTopLevel(string? name)
        {
            if (String.Equals(name, _PageNumber, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _PageNumber);
            if (String.Equals(name, _PageSize, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _PageSize);
            if (String.Equals(name, _ThreadId, StringComparison.OrdinalIgnoreCase)) return RetiredSurface.Find(RetiredSurfaceKindEnum.Field, _ThreadId);
            return null;
        }
    }
}
