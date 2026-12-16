namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Thrown when a hosted Admiral (1.8.0) refuses to send a request to a URL a tenant supplied (a model endpoint, a
    /// deployment environment or a verification step): a scheme other than http or https, or a host that is or resolves
    /// to a loopback, private, link-local, carrier-grade NAT, unspecified, multicast or other special-purpose address.
    /// REST answers 400 Bad Request.
    /// </summary>
    public class OutboundUrlRefusedException : ArgumentException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code for this refusal.
        /// </summary>
        public const string ErrorCode = "OutboundUrlRefused";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">Why the URL was refused.</param>
        /// <param name="paramName">The field that held the URL, or null.</param>
        public OutboundUrlRefusedException(string message, string? paramName = null)
            : base(message, paramName)
        {
        }

        #endregion
    }
}
