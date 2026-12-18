namespace Armada.Onboarding.Settings
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One Admiral the onboarding service provisions tenants on.
    /// </summary>
    public class AdmiralEntry
    {
        /// <summary>
        /// Identifier (<c>adm_</c> prefix). Default <c>adm_default</c>.
        /// </summary>
        /// <exception cref="ArgumentException">The value is empty or does not start with adm_.</exception>
        public string Id
        {
            get { return _Id; }
            set
            {
                if (String.IsNullOrWhiteSpace(value) || !value.StartsWith("adm_", StringComparison.Ordinal))
                    throw new ArgumentException("Admiral Id must start with adm_.", nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Display name.
        /// </summary>
        public string Name { get; set; } = "Default";

        /// <summary>
        /// Region label (informational).
        /// </summary>
        public string? Region { get; set; } = null;

        /// <summary>
        /// Base URL of the Admiral REST API. Default <c>http://localhost:7890</c>.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not an absolute http or https URL.</exception>
        public string BaseUrl
        {
            get { return _BaseUrl; }
            set
            {
                if (String.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? parsed)
                    || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                    throw new ArgumentException("Admiral BaseUrl must be an absolute http or https URL.", nameof(BaseUrl));
                _BaseUrl = value.Trim().TrimEnd('/');
            }
        }

        /// <summary>
        /// The URL people enter in the mobile app and Harbor to reach this Admiral. Defaults to <see cref="BaseUrl"/>.
        /// </summary>
        public string? PublicUrl { get; set; } = null;

        /// <summary>
        /// Provisioning credential of this Admiral (armada token create --kind provisioning). Never logged and never written to the default settings
        /// file; set it with <c>ARMADA_ONBOARDING_ADMIRAL_TOKEN</c> for the default Admiral.
        /// </summary>
        public string? SysadminToken { get; set; } = null;

        /// <summary>
        /// Whether new sign-ups are placed on this Admiral. Default true.
        /// </summary>
        public bool AcceptingSignups { get; set; } = true;

        /// <summary>
        /// The URL shown to people for this Admiral.
        /// </summary>
        [JsonIgnore]
        public string DisplayUrl
        {
            get { return String.IsNullOrWhiteSpace(PublicUrl) ? BaseUrl : PublicUrl!.TrimEnd('/'); }
        }

        private string _Id = "adm_default";
        private string _BaseUrl = "http://localhost:7890";
    }
}
