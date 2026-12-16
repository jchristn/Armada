namespace Armada.Onboarding.Payments
{
    using System;

    /// <summary>
    /// A webhook payload's signature is missing or wrong.
    /// </summary>
    public class PaymentSignatureException : Exception
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="inner">Inner exception.</param>
        public PaymentSignatureException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
