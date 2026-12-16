namespace Armada.Onboarding.Routes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Onboarding.Services;
    using WatsonWebserver.Core;

    /// <summary>
    /// Serves the built portal (<c>portal/dist</c>) with a single-page-app fallback to <c>index.html</c>. Unknown
    /// <c>/api/</c> paths get a JSON 404. When the portal was not built, a plain page says so.
    /// </summary>
    public class PortalStaticHandler
    {
        #region Private-Members

        private readonly string _Root;
        private readonly bool _Https;
        private static readonly Dictionary<string, string> _Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".html", "text/html; charset=utf-8" },
            { ".js", "application/javascript; charset=utf-8" },
            { ".mjs", "application/javascript; charset=utf-8" },
            { ".css", "text/css; charset=utf-8" },
            { ".json", "application/json; charset=utf-8" },
            { ".svg", "image/svg+xml" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".gif", "image/gif" },
            { ".ico", "image/x-icon" },
            { ".webp", "image/webp" },
            { ".woff", "font/woff" },
            { ".woff2", "font/woff2" },
            { ".txt", "text/plain; charset=utf-8" },
            { ".map", "application/json; charset=utf-8" }
        };

        private const string _NotBuilt =
            "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Armada</title></head><body>" +
            "<h1>Portal not built</h1><p>The portal files were not found. Build them with " +
            "<code>cd src/Armada.Onboarding/portal &amp;&amp; npm ci &amp;&amp; npm run build</code>. " +
            "The API is available at <code>/api/v1</code>.</p></body></html>";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="root">Directory holding <c>index.html</c> and the assets.</param>
        /// <param name="https">Whether the public URL is HTTPS (adds HSTS).</param>
        /// <exception cref="ArgumentNullException">The root is null.</exception>
        public PortalStaticHandler(string root, bool https)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            _Root = Path.GetFullPath(root);
            _Https = https;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Handle a request no API route matched.
        /// </summary>
        /// <param name="ctx">Context.</param>
        /// <returns>Task.</returns>
        public async Task HandleAsync(HttpContextBase ctx)
        {
            ArgumentNullException.ThrowIfNull(ctx);
            string path = ctx.Request.Url.RawWithoutQuery ?? "/";
            if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) || String.Equals(path, "/api", StringComparison.OrdinalIgnoreCase))
            {
                await RouteRegistrar.WriteErrorAsync(ctx.Response, OnboardingException.NotFound("No such API route."), _Https).ConfigureAwait(false);
                return;
            }

            SecurityHeaders.Apply(ctx.Response, _Https);
            string method = ctx.Request.Method.ToString().ToUpperInvariant();
            if (method != "GET" && method != "HEAD")
            {
                ctx.Response.StatusCode = 405;
                await ctx.Response.Send().ConfigureAwait(false);
                return;
            }

            string index = Path.Combine(_Root, "index.html");
            if (!File.Exists(index))
            {
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "text/html; charset=utf-8";
                await ctx.Response.Send(_NotBuilt).ConfigureAwait(false);
                return;
            }

            string? file = Resolve(path);
            if (file == null)
            {
                if (Path.HasExtension(path))
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.ContentType = "text/plain; charset=utf-8";
                    await ctx.Response.Send("Not found").ConfigureAwait(false);
                    return;
                }

                file = index;
            }

            bool isIndex = String.Equals(file, index, StringComparison.Ordinal);
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = _Types.TryGetValue(Path.GetExtension(file), out string? type) ? type : "application/octet-stream";
            ctx.Response.Headers["Cache-Control"] = isIndex ? "no-cache" : path.StartsWith("/assets/", StringComparison.Ordinal) ? "public, max-age=31536000, immutable" : "public, max-age=3600";
            byte[] data = await File.ReadAllBytesAsync(file).ConfigureAwait(false);
            await ctx.Response.Send(data).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private string? Resolve(string urlPath)
        {
            string relative = Uri.UnescapeDataString(urlPath).TrimStart('/');
            if (relative.Length == 0) return null;
            if (relative.Contains('\0')) return null;
            string full = Path.GetFullPath(Path.Combine(_Root, relative));
            if (!full.StartsWith(_Root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return null;
            return File.Exists(full) ? full : null;
        }

        #endregion
    }
}
