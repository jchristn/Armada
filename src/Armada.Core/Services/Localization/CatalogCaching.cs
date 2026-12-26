namespace Armada.Core.Services.Localization
{
    using System;
    using System.Linq;
    using System.Security.Cryptography;

    /// <summary>
    /// Lets a browser keep a catalog file until its content changes: an ETag of the content, compared with what the browser has.
    /// </summary>
    public static class CatalogCaching
    {
        /// <summary>
        /// The <c>Cache-Control</c> of a catalog file: keep it, but ask each time whether it is current.
        /// </summary>
        public const string CacheControl = "no-cache";

        /// <summary>
        /// Whether a dashboard path is a catalog file.
        /// </summary>
        /// <param name="path">Canonical URL path.</param>
        /// <returns>True for a path under <c>/dashboard/i18n/</c>.</returns>
        public static bool Applies(string? path)
        {
            return path != null && path.StartsWith("/dashboard/i18n/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The ETag of a file's content.
        /// </summary>
        /// <param name="content">Content.</param>
        /// <returns>A quoted ETag.</returns>
        /// <exception cref="ArgumentNullException">Thrown when content is null.</exception>
        public static string Tag(byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            return "\"" + Convert.ToHexString(SHA256.HashData(content)).Substring(0, 32).ToLowerInvariant() + "\"";
        }

        /// <summary>
        /// Whether the caller already has the content.
        /// </summary>
        /// <param name="ifNoneMatch">The <c>If-None-Match</c> header, or null.</param>
        /// <param name="tag">The content's <see cref="Tag"/>.</param>
        /// <returns>True when a 304 answers the request.</returns>
        public static bool IsCurrent(string? ifNoneMatch, string tag)
        {
            if (String.IsNullOrEmpty(ifNoneMatch)) return false;
            return ifNoneMatch.Split(',').Select(t => t.Trim()).Any(t => t == "*" || String.Equals(t.StartsWith("W/", StringComparison.Ordinal) ? t.Substring(2) : t, tag, StringComparison.Ordinal));
        }
    }
}
