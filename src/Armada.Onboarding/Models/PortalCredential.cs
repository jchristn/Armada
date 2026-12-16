namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// A credential as the portal shows it (no token).
    /// </summary>
    public class PortalCredential
    {
        /// <summary>
        /// Credential id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Active.
        /// </summary>
        public bool Active { get; set; } = false;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Owner user id.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Owner email.
        /// </summary>
        public string? UserEmail { get; set; } = null;
    }
}
