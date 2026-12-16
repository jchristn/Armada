namespace Armada.Onboarding.Payments
{
    using System;

    /// <summary>
    /// The payment provider refused or failed a call.
    /// </summary>
    public class PaymentProviderException : Exception
    {
        /// <summary>
        /// Whether the provider refused because of the customer's card or input (shown to the person), as opposed to
        /// an outage or configuration problem.
        /// </summary>
        public bool UserFacing { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="userFacing">Whether the message is for the person.</param>
        /// <param name="inner">Inner exception.</param>
        public PaymentProviderException(string message, bool userFacing = false, Exception? inner = null) : base(message, inner)
        {
            UserFacing = userFacing;
        }
    }
}
