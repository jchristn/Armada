namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What to change on a stored secret. A part left null stays as it is.
    /// </summary>
    public class SecretChange
    {
        /// <summary>
        /// New name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// New description. An empty one removes it.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// New value. The old expiry goes with the old value.
        /// </summary>
        public string? Value { get; set; } = null;

        /// <summary>
        /// New expiry, in UTC.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// True to remove the expiry.
        /// </summary>
        public bool RemoveExpiry { get; set; } = false;

        /// <summary>
        /// New provider key (see <see cref="SecretReference.Key"/>).
        /// </summary>
        public string? ReferenceKey { get; set; } = null;

        /// <summary>
        /// New field of the provider's answer. An empty one removes it.
        /// </summary>
        public string? ReferenceField { get; set; } = null;

        /// <summary>
        /// New lease options.
        /// </summary>
        public SecretLeaseOptions? Lease { get; set; } = null;
    }
}
