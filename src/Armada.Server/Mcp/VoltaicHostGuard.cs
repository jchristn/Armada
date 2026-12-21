namespace Armada.Server.Mcp
{
    using System;
    using System.Net;
    using Armada.Core.Services;
    using Voltaic.Mcp;

    /// <summary>
    /// Refuses a request to the MCP listener whose <c>Host</c> is not a name the listener is bound to. A web page whose name was
    /// pointed at this computer after it loaded (DNS rebinding) still sends its own name there.
    /// </summary>
    /// <remarks>
    /// On macOS and Linux .NET compares the Host itself and answers 404 before this guard is asked. On Windows the system's own
    /// HTTP server takes requests for a prefix with an IP address whatever their Host says, so 127.0.0.1 answered to every name.
    /// The guard answers 403, on every path. Voltaic (2.7.0) answers the health check and a preflight without its authentication
    /// handler, so the check cannot live there.
    /// </remarks>
    internal static class VoltaicHostGuard
    {
        /// <summary>
        /// Refuse other hosts from now on. A listener on all interfaces is left alone: any name that reaches it is right.
        /// </summary>
        /// <param name="server">The server, right after it started to listen; it has no listener before.</param>
        /// <param name="hostname">The host name it is bound with.</param>
        /// <returns>False when the listener of the MCP library could not be read, so that nothing is guarded.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        internal static bool Install(McpHttpServer server, string? hostname)
        {
            ArgumentNullException.ThrowIfNull(server);
            if (IsWildcard(hostname)) return true;
            HttpListener? listener = VoltaicLoopbackHosts.ListenerOf(server);
            if (listener == null) return false;
            listener.AuthenticationSchemeSelectorDelegate = request => Select(hostname, request);
            return true;
        }

        /// <summary>
        /// Whether a listener bound with a host name answers to a <c>Host</c> header.
        /// </summary>
        /// <param name="bound">The host name the listener is bound with.</param>
        /// <param name="header">The header, with or without a port, or null when the request has none.</param>
        /// <returns>True for the bound name, for every loopback name when a loopback name is bound, and for all when all interfaces are.</returns>
        internal static bool Allows(string? bound, string? header)
        {
            if (IsWildcard(bound)) return true;
            string asked = NameOf(header);
            if (asked.Length == 0) return false;
            if (String.Equals(asked, bound!.Trim().Trim('[', ']'), StringComparison.OrdinalIgnoreCase)) return true;
            return ArmadaMcpConfigBuilder.IsLoopbackHost(bound) && ArmadaMcpConfigBuilder.IsLoopbackHost(asked);
        }

        private static AuthenticationSchemes Select(string? hostname, HttpListenerRequest request)
        {
            if (Allows(hostname, request.UserHostName)) return AuthenticationSchemes.Anonymous;
            // No scheme means 403 from the listener on Windows, and nothing elsewhere. The origin "null" is one that Voltaic refuses
            // with a 403 before it looks at anything else, so the request ends there on every system.
            request.Headers["Origin"] = "null";
            return AuthenticationSchemes.None;
        }

        private static bool IsWildcard(string? hostname)
        {
            return String.IsNullOrWhiteSpace(hostname) || hostname == "*" || hostname == "+" || hostname == "0.0.0.0";
        }

        // "name", "name:port", "[::1]" or "[::1]:port". Anything else is no name of ours and is compared as it is.
        private static string NameOf(string? header)
        {
            string value = (header ?? String.Empty).Trim();
            if (value.StartsWith('['))
            {
                int end = value.IndexOf(']');
                return end < 0 ? value : value.Substring(1, end - 1);
            }

            int colon = value.IndexOf(':');
            return colon < 0 ? value : value.Substring(0, colon);
        }
    }
}
