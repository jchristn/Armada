namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An onboarding staff account.
    /// </summary>
    public class StaffUser
    {
        /// <summary>
        /// Identifier (stf_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Lowercased email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Display name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// PBKDF2 password hash.
        /// </summary>
        [JsonIgnore]
        public string PasswordHash { get; set; } = "";

        /// <summary>
        /// Role.
        /// </summary>
        public string Role { get; set; } = "Admin";

        /// <summary>
        /// Whether the account can sign in.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last sign-in.
        /// </summary>
        public DateTime? LastLoginUtc { get; set; } = null;
    }
}
