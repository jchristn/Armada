namespace Armada.Core.Harbor
{
    using System;

    /// <summary>
    /// That a person looked at a secret's value on a Harbor's computer, and why. Never the value.
    /// </summary>
    public class HarborHeldSecretReveal
    {
        /// <summary>
        /// Identifier of the reveal (rvl_), made on the Harbor so that a repeated report is recorded once.
        /// </summary>
        public string RevealId { get; set; } = "";

        /// <summary>
        /// Secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// The reason the person gave.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime RevealedUtc { get; set; }
    }
}
