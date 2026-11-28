namespace Armada.Core.Services.Pricing
{
    using System;

    /// <summary>
    /// Raised when a Weathertop request fails: a transport error, a timeout, a non-success status or a response that is not
    /// the expected JSON. <see cref="StatusCode"/> is the HTTP status when one was received.
    /// </summary>
    public class WeathertopRequestException : Exception
    {
        #region Public-Members

        /// <summary>
        /// HTTP status code, or null when no response was received.
        /// </summary>
        public int? StatusCode { get; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What failed.</param>
        /// <param name="statusCode">HTTP status code, or null.</param>
        public WeathertopRequestException(string message, int? statusCode = null) : base(message)
        {
            StatusCode = statusCode;
        }

        /// <summary>
        /// Instantiate with an inner exception.
        /// </summary>
        /// <param name="message">What failed.</param>
        /// <param name="inner">Underlying error.</param>
        public WeathertopRequestException(string message, Exception inner) : base(message, inner)
        {
        }

        #endregion
    }
}
