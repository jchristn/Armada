namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// An Admiral row in the onboarding database. The sysadmin token is never stored here; CredentialReference names where it comes from.
    /// </summary>
    public class AdmiralRecord
    {
        /// <summary>
        /// Identifier (adm_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Display name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// REST base URL.
        /// </summary>
        public string BaseUrl { get; set; } = "";

        /// <summary>
        /// Region label.
        /// </summary>
        public string? Region { get; set; } = null;

        /// <summary>
        /// Where the sysadmin credential is kept (for example settings:adm_default).
        /// </summary>
        public string CredentialReference { get; set; } = "";

        /// <summary>
        /// Whether new tenants are placed here.
        /// </summary>
        public bool AcceptingSignups { get; set; } = true;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
