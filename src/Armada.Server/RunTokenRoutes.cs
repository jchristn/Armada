namespace Armada.Server
{
    using System;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// The REST routes a run token opens (AG-6.9): storing, listing and reading artifacts, so a mission on a Harbor uploads
    /// over HTTPS and never over the Harbor link. Everything else a run does goes through its MCP connection.
    /// </summary>
    internal static class RunTokenRoutes
    {
        /// <summary>
        /// Whether a run token is accepted on a route.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="rawPath">Raw path without a querystring.</param>
        /// <returns>True for the artifact routes a run uses.</returns>
        internal static bool Allows(string? method, string? rawPath)
        {
            UrlPathCanonicalizationResult path = UrlPathCanonicalizer.Canonicalize(rawPath);
            if (!path.Success || !path.StartsWithSegments("api", "v1", "artifacts")) return false;
            bool get = String.Equals(method, "GET", StringComparison.OrdinalIgnoreCase);
            bool post = String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
            switch (path.Segments.Count)
            {
                case 3: return get || post;
                case 4: return get || (post && String.Equals(path.Segments[3], "enumerate", StringComparison.OrdinalIgnoreCase));
                case 5:
                    return (get && String.Equals(path.Segments[4], "content", StringComparison.OrdinalIgnoreCase))
                        || (post && String.Equals(path.Segments[4], "attachments", StringComparison.OrdinalIgnoreCase));
                default: return false;
            }
        }

        /// <summary>
        /// The tool that does what an allowed route does, so a run has the same authority on both.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <returns>put_artifact, or get_artifact for a read and for a list, which holds only the run's own.</returns>
        internal static string ToolFor(string? method, string? template)
        {
            bool reads = String.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) || (template ?? "").TrimEnd('/').EndsWith("/enumerate", StringComparison.OrdinalIgnoreCase);
            return reads ? "get_artifact" : "put_artifact";
        }
    }
}
