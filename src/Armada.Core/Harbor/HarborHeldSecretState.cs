namespace Armada.Core.Harbor
{
    using System;

    /// <summary>
    /// One secret with a value on a Harbor's computer. Never the value.
    /// </summary>
    public class HarborHeldSecretState
    {
        /// <summary>
        /// Secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// When the value was entered, in UTC.
        /// </summary>
        public DateTime ValueSetUtc { get; set; }

        /// <summary>
        /// When the value expires, in UTC, as entered with it. Null for no expiry.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;
    }
}
