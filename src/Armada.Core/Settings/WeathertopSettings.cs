namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Optional Weathertop integration (ArmadaSettings.Weathertop). Weathertop (https://weathertop.info, MIT open source)
    /// publishes AI provider rate cards. When <see cref="Enabled"/> is true the Admiral downloads the rate cards with GET
    /// requests only, caches them in memory, and prices recorded token usage locally, so the usage views can show an
    /// API-equivalent cost. Armada never sends usage, model names from usage, or token counts to Weathertop. Enabled by
    /// default against the public instance; when disabled no outbound request is made and the usage responses carry no
    /// cost fields. Every value applies live.
    /// </summary>
    public class WeathertopSettings
    {
        #region Public-Members

        /// <summary>
        /// Default Weathertop base URL (the public instance).
        /// </summary>
        public const string DefaultBaseUrl = "https://weathertop.info";

        /// <summary>
        /// Smallest refresh interval in minutes.
        /// </summary>
        public const int MinimumRefreshIntervalMinutes = 5;

        /// <summary>
        /// Largest refresh interval in minutes (one week).
        /// </summary>
        public const int MaximumRefreshIntervalMinutes = 10080;

        /// <summary>
        /// Smallest request timeout in seconds.
        /// </summary>
        public const int MinimumRequestTimeoutSeconds = 1;

        /// <summary>
        /// Largest request timeout in seconds.
        /// </summary>
        public const int MaximumRequestTimeoutSeconds = 120;

        /// <summary>
        /// Whether rate cards are fetched and usage is priced. Default true (the public instance at
        /// <see cref="DefaultBaseUrl"/>); set false for an Admiral that must make no outbound request.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Base URL of the Weathertop service, for example https://weathertop.info or http://weathertop:8000 for a local
        /// container. Must be an absolute http or https URL; a trailing slash is removed. Null or blank restores the default.
        /// </summary>
        /// <exception cref="ArgumentException">Thrown when the value is not an absolute http or https URL.</exception>
        public string BaseUrl
        {
            get => _BaseUrl;
            set => _BaseUrl = NormalizeBaseUrl(value);
        }

        /// <summary>
        /// How often the rate cards are refreshed while enabled, in minutes. Default 60, clamped to 5..10080.
        /// </summary>
        public int RefreshIntervalMinutes
        {
            get => _RefreshIntervalMinutes;
            set => _RefreshIntervalMinutes = Math.Clamp(value, MinimumRefreshIntervalMinutes, MaximumRefreshIntervalMinutes);
        }

        /// <summary>
        /// Timeout of one request to Weathertop, in seconds. Default 15, clamped to 1..120.
        /// </summary>
        public int RequestTimeoutSeconds
        {
            get => _RequestTimeoutSeconds;
            set => _RequestTimeoutSeconds = Math.Clamp(value, MinimumRequestTimeoutSeconds, MaximumRequestTimeoutSeconds);
        }

        #endregion

        #region Private-Members

        private string _BaseUrl = DefaultBaseUrl;
        private int _RefreshIntervalMinutes = 60;
        private int _RequestTimeoutSeconds = 15;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public WeathertopSettings()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Copy every value from another instance, in place (the pricing service holds this object).
        /// </summary>
        /// <param name="source">Values to copy.</param>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public void CopyFrom(WeathertopSettings source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            Enabled = source.Enabled;
            BaseUrl = source.BaseUrl;
            RefreshIntervalMinutes = source.RefreshIntervalMinutes;
            RequestTimeoutSeconds = source.RequestTimeoutSeconds;
        }

        /// <summary>
        /// A copy of these settings.
        /// </summary>
        /// <returns>Copy.</returns>
        public WeathertopSettings Copy()
        {
            WeathertopSettings copy = new WeathertopSettings();
            copy.CopyFrom(this);
            return copy;
        }

        /// <summary>
        /// Normalize a base URL: blank is the default, the value is trimmed and a trailing slash is removed.
        /// </summary>
        /// <param name="value">Candidate URL.</param>
        /// <returns>Normalized URL.</returns>
        /// <exception cref="ArgumentException">Thrown when the value is not an absolute http or https URL.</exception>
        public static string NormalizeBaseUrl(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return DefaultBaseUrl;
            string trimmed = value.Trim().TrimEnd('/');
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || String.IsNullOrEmpty(uri.Host)
                || !String.IsNullOrEmpty(uri.Query)
                || !String.IsNullOrEmpty(uri.Fragment))
            {
                throw new ArgumentException("Weathertop BaseUrl must be an absolute http or https URL without a query.", nameof(BaseUrl));
            }

            return trimmed;
        }

        #endregion
    }
}
