namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core;
    using Armada.Core.Authorization;

    /// <summary>
    /// What to say when no route answers a request: the methods the address takes, the list route of a collection, or the
    /// address the caller may have meant.
    /// </summary>
    internal static class UnknownRouteMessage
    {
        private const string _Api = "/api/v1";
        private static readonly string[] _Methods = new string[] { "GET", "POST", "PUT", "PATCH", "DELETE" };

        internal static string For(string method, string? path)
        {
            string asked = String.IsNullOrEmpty(path) ? "/" : path.TrimEnd('/');
            if (asked.Length > 200) asked = asked.Substring(0, 197) + "...";
            if (asked.Length == 0) asked = "/";
            if (!asked.StartsWith(_Api, StringComparison.OrdinalIgnoreCase))
                return "Nothing is served at " + asked + ". The REST API is under " + _Api + ", its description at GET /openapi.json, and the dashboard at /dashboard.";

            string start = "There is no route " + method + " " + asked + ". ";
            bool listed = Answers("POST", asked + "/enumerate");
            string list = listed ? "To list, send POST " + asked + "/enumerate with {} or filters as the body. " : String.Empty;
            List<string> methods = _Methods.Where(m => Answers(m, asked)).ToList();
            if (methods.Count > 0) return (start + "This address takes " + String.Join(", ", methods) + ". " + (method == "GET" ? list : String.Empty)).TrimEnd();
            if (listed) return start + list.TrimEnd();
            string? near = Nearest(asked);
            return start + (near == null ? String.Empty : "Did you mean " + near + "? ") + "GET /openapi.json describes every route.";
        }

        private static bool Answers(string method, string path)
        {
            return RouteAuthorizationRegistry.TryResolvePath(method, path, out AuthorizationRequirement? _, out string? _);
        }

        // Only the collection is compared: "vessel" for "vessels", "mission_s" for "missions".
        private static string? Nearest(string path)
        {
            string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) return null;
            string? best = NearestName.Of(parts[2], RouteAuthorizationRegistry.GetDeclaredRoutes()
                .Select(r => r.Split('/')).Where(r => r.Length > 3 && r[3][0] != '{').Select(r => r[3]));
            return best == null || String.Equals(best, parts[2], StringComparison.OrdinalIgnoreCase) ? null : _Api + "/" + best;
        }
    }
}
