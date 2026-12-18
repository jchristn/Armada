namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where each kind of credential is accepted (AG-2.6). A session and a personal token work on REST and the socket, a
    /// harness token on MCP only, a Harbor credential on the link and for what its own status window reads, and the
    /// provisioning credential for the calls that the account portal makes with it (AG-2.23).
    /// </summary>
    public static class CredentialSurface
    {
        /// <summary>
        /// The calls the account portal (src/Armada.Onboarding) makes with the provisioning credential, which is all the
        /// credential reaches. DELETE of a tenant works only as a purge. Everything else the portal does in the person's own
        /// session. A new call of the portal needs its line here, and <c>E2E.TokenReveal</c> makes each of them.
        /// </summary>
        public static IReadOnlyList<string> ProvisioningCalls { get; } = new List<string>
        {
            "POST tenants",
            "GET tenants/{id}",
            "DELETE tenants/{id}",
            "PUT tenants/{id}/state",
            "PUT tenants/{id}/entitlements",
            "GET tenants/{id}/usage",
            "GET tenants/{id}/exports",
            "POST tenants/{id}/exports",
            "GET tenants/{id}/exports/{id}/download",
            "POST users",
            "POST users/verify-password",
            "GET users/{id}",
            "PUT users/{id}",
            "POST credentials",
            "GET account-notices",
            "POST account-notices/{id}/sent"
        };

        /// <summary>
        /// Whether a caller's credential is accepted on a REST route at all. What the caller may do there is decided after.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Path without its query string.</param>
        /// <returns>True when it is.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        public static bool AllowsRest(AuthContext caller, string? method, string? path)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            switch (caller.CredentialKind)
            {
                case CredentialKindEnum.Session:
                case CredentialKindEnum.Personal:
                    return true;
                case CredentialKindEnum.Harbor:
                    return AllowsHarbor(caller.CredentialScope, method, Segments(path));
                case CredentialKindEnum.Provisioning:
                    return AllowsProvisioning(method, Segments(path));
                default:
                    return false;
            }
        }

        /// <summary>
        /// Whether a caller's credential is accepted on the MCP endpoint: a personal or harness token, or the token of a run.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <returns>True when it is.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        public static bool AllowsMcp(AuthContext caller)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return caller.CredentialKind == null || caller.CredentialKind == CredentialKindEnum.Personal || caller.CredentialKind == CredentialKindEnum.Harness;
        }

        /// <summary>
        /// Whether a caller's credential may open the socket: a session or a personal token.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        public static bool AllowsSocket(AuthContext caller)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return caller.CredentialKind == CredentialKindEnum.Session || caller.CredentialKind == CredentialKindEnum.Personal;
        }

        /// <summary>
        /// Whether a tenant is the operator's own, where the provisioning credential does nothing.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <returns>True for the default tenant and the system's.</returns>
        public static bool IsOperatorTenant(string? tenantId)
        {
            return String.Equals(tenantId, Constants.DefaultTenantId, StringComparison.OrdinalIgnoreCase) || String.Equals(tenantId, Constants.SystemTenantId, StringComparison.OrdinalIgnoreCase);
        }

        private static bool AllowsHarbor(string? harborId, string? method, string[] segments)
        {
            if (!String.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) || segments.Length == 0) return false;
            if (segments.Length == 1) return Is(segments[0], "whoami") || Is(segments[0], "status");
            if (String.IsNullOrEmpty(harborId) || !Is(segments[0], "harbors") || !String.Equals(segments[1], harborId, StringComparison.Ordinal)) return false;
            return segments.Length == 2 || (segments.Length == 3 && (Is(segments[2], "metrics") || Is(segments[2], "jobs")));
        }

        private static bool AllowsProvisioning(string? method, string[] segments)
        {
            if (segments.Length > 1 && Is(segments[0], "tenants") && IsOperatorTenant(segments[1])) return false;
            return ProvisioningCalls.Any(call => Matches(call, method, segments));
        }

        private static bool Matches(string call, string? method, string[] segments)
        {
            string[] parts = call.Split(' ', '/');
            if (parts.Length != segments.Length + 1 || !Is(method ?? String.Empty, parts[0])) return false;
            for (int i = 0; i < segments.Length; i++)
            {
                if (parts[i + 1] != "{id}" && !Is(segments[i], parts[i + 1])) return false;
            }

            return true;
        }

        private static string[] Segments(string? path)
        {
            string[] segments = (path ?? String.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
            return segments.Length > 2 && Is(segments[0], "api") && Is(segments[1], "v1") ? segments[2..] : Array.Empty<string>();
        }

        private static bool Is(string value, string expected)
        {
            return String.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
        }
    }
}
