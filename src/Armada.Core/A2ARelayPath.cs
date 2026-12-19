namespace Armada.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Addresses of A2A agents behind a proxy: <c>/instances/{instanceId}/a2a/{tenant}/...</c> on the proxy is
    /// <c>/a2a/{tenant}/...</c> on the Admiral that the instance is (AG-4.17).
    /// </summary>
    public static class A2ARelayPath
    {
        private const string _Instances = "instances";
        private const string _A2A = "a2a";

        /// <summary>
        /// Read the instance and the Admiral's path out of a path of the proxy.
        /// </summary>
        /// <param name="path">Canonical path.</param>
        /// <param name="instanceId">The instance.</param>
        /// <param name="admiralPath">The path on the Admiral.</param>
        /// <returns>Whether the path is one of an A2A agent.</returns>
        /// <exception cref="ArgumentNullException">Thrown when path is null.</exception>
        public static bool TryRead(UrlPathCanonicalizationResult path, out string instanceId, out string admiralPath)
        {
            ArgumentNullException.ThrowIfNull(path);
            instanceId = "";
            admiralPath = "";
            if (!path.Success || path.Segments.Count < 4 || path.Segments[0] != _Instances || path.Segments[2] != _A2A) return false;
            instanceId = path.Segments[1];
            admiralPath = Join(path.Segments.Skip(2));
            return true;
        }

        /// <summary>
        /// Check a path that came through the tunnel and write it in one form.
        /// </summary>
        /// <param name="rawPath">Path as received.</param>
        /// <param name="admiralPath">The path on the Admiral.</param>
        /// <returns>Whether it is a path of an A2A agent.</returns>
        public static bool TryNormalize(string? rawPath, out string admiralPath)
        {
            admiralPath = "";
            UrlPathCanonicalizationResult path = UrlPathCanonicalizer.Canonicalize(rawPath);
            if (!path.Success || path.Segments.Count < 2 || path.Segments[0] != _A2A) return false;
            admiralPath = Join(path.Segments);
            return true;
        }

        /// <summary>
        /// The address that a2a.publicBaseUrl has when the proxy at a tunnel URL relays A2A for an instance.
        /// </summary>
        /// <param name="tunnelUrl">The tunnel's address, ws or wss.</param>
        /// <param name="instanceId">The instance.</param>
        /// <returns>The address, without a trailing slash.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string PublicBaseUrl(Uri tunnelUrl, string instanceId)
        {
            ArgumentNullException.ThrowIfNull(tunnelUrl);
            if (String.IsNullOrEmpty(instanceId)) throw new ArgumentNullException(nameof(instanceId));
            string root = tunnelUrl.AbsolutePath.TrimEnd('/');
            if (root.EndsWith("/tunnel", StringComparison.OrdinalIgnoreCase)) root = root.Substring(0, root.Length - "/tunnel".Length);
            bool secure = tunnelUrl.Scheme == "wss" || tunnelUrl.Scheme == Uri.UriSchemeHttps;
            string port = tunnelUrl.Port < 0 || tunnelUrl.Port == (secure ? 443 : 80) ? "" : ":" + tunnelUrl.Port;
            return (secure ? "https://" : "http://") + tunnelUrl.Host + port + root + "/" + _Instances + "/" + Uri.EscapeDataString(instanceId);
        }

        // A method of the HTTP+JSON binding has a colon (message:send), which a path may hold and agents expect unescaped.
        private static string Join(IEnumerable<string> segments)
        {
            return "/" + String.Join("/", segments.Select(s => Uri.EscapeDataString(s).Replace("%3A", ":", StringComparison.Ordinal)));
        }
    }
}
