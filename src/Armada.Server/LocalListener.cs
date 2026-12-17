namespace Armada.Server
{
    using System;
    using System.Net;
    using Armada.Core.Settings;

    /// <summary>
    /// Addresses of the Admiral's own REST listener, for the parts of the Admiral that call it over loopback.
    /// </summary>
    internal static class LocalListener
    {
        #region Public-Methods

        /// <summary>
        /// The URI of a path on the listener.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="path">Escaped path, starting with a slash.</param>
        /// <param name="query">Query string without the question mark, or empty.</param>
        /// <returns>URI.</returns>
        internal static Uri BuildUri(ArmadaSettings settings, string path, string? query)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (String.IsNullOrEmpty(path)) throw new ArgumentNullException(nameof(path));
            string scheme = settings.Rest.Ssl ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
            string root = new UriBuilder(scheme, ResolveHost(settings), settings.AdmiralPort).Uri.GetLeftPart(UriPartial.Authority);
            return new Uri(root + path + (String.IsNullOrEmpty(query) ? String.Empty : "?" + query));
        }

        /// <summary>
        /// The host to reach the listener at: loopback when it listens on every interface, else the configured host.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>Host.</returns>
        internal static string ResolveHost(ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            string configured = (settings.Rest.Hostname ?? String.Empty).Trim();
            if (configured.Length == 0
                || String.Equals(configured, "localhost", StringComparison.OrdinalIgnoreCase)
                || configured == "0.0.0.0"
                || configured == "::"
                || configured == "*")
                return IPAddress.Loopback.ToString();
            return configured;
        }

        #endregion
    }
}
