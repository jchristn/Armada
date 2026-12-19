namespace Armada.Core.Harbor
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One secret as a Harbor's computer keeps it (AG-8.33). <see cref="Protected"/> is ciphertext; the key is in that computer's
    /// credential store.
    /// </summary>
    public class HostSecretRecord
    {
        /// <summary>
        /// Secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Name at the Admiral.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Kind.
        /// </summary>
        public SecretKindEnum Kind { get; set; } = SecretKindEnum.Token;

        /// <summary>
        /// What it is for, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Whether the Admiral still lists it. One it does not list is not handed out.
        /// </summary>
        public bool Listed { get; set; } = true;

        /// <summary>
        /// The encrypted value, or null while none was entered.
        /// </summary>
        public string? Protected { get; set; } = null;

        /// <summary>
        /// When the value was entered, in UTC.
        /// </summary>
        public DateTime? ValueSetUtc { get; set; } = null;

        /// <summary>
        /// When the value expires, in UTC, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When a run last got the value, in UTC, or null.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;
    }
}
