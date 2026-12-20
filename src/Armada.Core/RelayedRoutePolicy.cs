namespace Armada.Core
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Which Admiral API routes a caller may reach through the remote-access Proxy. The one list both sides use: the Proxy
    /// refuses before it relays, and the Admiral refuses the same routes on traffic its relay marked, which also covers
    /// WebSocket commands, because the Proxy passes socket frames unread. A route is allowed unless it is listed here, so
    /// new routes pass unchanged; an act that must not cross the relay is added to this list. The path is canonicalized
    /// once with <see cref="UrlPathCanonicalizer"/> and matched by its canonical segments; a template segment "*" matches any one
    /// segment, such as an id. Pure and thread-safe.
    /// </summary>
    public static class RelayedRoutePolicy
    {
        #region Private-Members

        private const string _AnySegment = "*";
        private static readonly string[] _ApiPrefix = new string[] { "api", "v1" };

        /// <summary>
        /// Routes (segments after /api/v1) refused for every method.
        /// </summary>
        private static readonly string[] _PeerRegistration = new string[] { "a2a", "peers" };

        private static readonly List<string[]> _BlockedRoutes = new List<string[]>
        {
            new string[] { "status", "shutdown" },
            new string[] { "server", "stop" },
            new string[] { "server", "restart" },
            new string[] { "server", "rebuild" },
            new string[] { "server", "rollback" },
            new string[] { "status", "factory-reset" },
            new string[] { "server", "reset" },
            new string[] { "restore" },
            new string[] { "account", "password" },

            // Commands a person chooses on a host stay at the Admiral (O-26). A check with a command override, its retry and a
            // fleet action that runs a command are told apart by their body or stored record, so the Admiral refuses those.
            new string[] { "harbors", _AnySegment, "probe" },
            new string[] { "workspace", "vessels", _AnySegment, "exec" },

            // Turning on a standing approval of such commands is held the same way. Listing and revoking one are not.
            new string[] { "standing-approvals" }
        };

        /// <summary>
        /// Routes (segments after /api/v1) allowed for POST before the administrative write block applies.
        /// </summary>
        private static readonly List<string[]> _AllowedLoginPostRoutes = new List<string[]>
        {
            new string[] { "authenticate" },
            new string[] { "tenants", "lookup" }
        };

        /// <summary>
        /// First segment after /api/v1 of administrative resources that may only be read through the relay.
        /// </summary>
        private static readonly HashSet<string> _ReadOnlyAdministrativeResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "settings",
            "tenants",
            "users",
            "credentials",
            "secrets",
            "secret-grants",
            "secret-uses",
            "tool-servers",
            "outbound"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Decide whether a relayed request may be carried out.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path without its query string.</param>
        /// <returns>The decision. A path that is malformed or outside /api/v1 is refused.</returns>
        public static RelayedRouteDecision Evaluate(string? method, string? path)
        {
            string verb = (method ?? String.Empty).Trim().ToUpperInvariant();
            UrlPathCanonicalizationResult canonical = UrlPathCanonicalizer.Canonicalize(path);
            if (!canonical.Success)
                return RelayedRouteDecision.Refuse(400, "Relay request path is not in canonical form (" + canonical.Rejection + ").");

            if (!canonical.StartsWithSegments(_ApiPrefix) || canonical.Segments.Count <= _ApiPrefix.Length)
                return RelayedRouteDecision.Refuse(400, "Only Armada API routes under /api/v1/* can be relayed.");

            List<string> route = canonical.Segments.GetRange(_ApiPrefix.Length, canonical.Segments.Count - _ApiPrefix.Length);
            if (Matches(_BlockedRoutes, route))
                return RelayedRouteDecision.Refuse(403, "This Armada route is blocked by proxy policy for remote access.");

            bool isRead = String.Equals(verb, "GET", StringComparison.Ordinal) || String.Equals(verb, "HEAD", StringComparison.Ordinal);
            // A list is also read with POST <resource>/enumerate.
            isRead = isRead || (String.Equals(verb, "POST", StringComparison.Ordinal) && route.Count > 1 && String.Equals(route[route.Count - 1], "enumerate", StringComparison.OrdinalIgnoreCase));
            bool isLoginPost = String.Equals(verb, "POST", StringComparison.Ordinal) && Matches(_AllowedLoginPostRoutes, route);
            // Registering a peer answers with its credential, which is shown once and belongs in no relayed answer (AG-4.31).
            if (String.Equals(verb, "POST", StringComparison.Ordinal) && RouteEquals(route, _PeerRegistration))
                return RelayedRouteDecision.Refuse(403, "Registering a peer is blocked by proxy policy for remote access, because the answer holds its credential.");

            if (!isRead && !isLoginPost && _ReadOnlyAdministrativeResources.Contains(route[0]))
                return RelayedRouteDecision.Refuse(403, "This administrative Armada route is blocked by proxy policy for remote access.");

            return RelayedRouteDecision.Allow(canonical.Path);
        }

        #endregion

        #region Private-Methods

        private static bool Matches(List<string[]> templates, List<string> route)
        {
            foreach (string[] template in templates)
            {
                if (RouteEquals(route, template)) return true;
            }

            return false;
        }

        private static bool RouteEquals(List<string> route, string[] template)
        {
            if (route.Count != template.Length) return false;
            for (int i = 0; i < template.Length; i++)
            {
                if (template[i] == _AnySegment) continue;
                if (!String.Equals(route[i], template[i], StringComparison.OrdinalIgnoreCase)) return false;
            }

            return true;
        }

        #endregion
    }
}
