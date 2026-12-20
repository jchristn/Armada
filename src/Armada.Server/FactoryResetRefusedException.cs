namespace Armada.Server
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A factory reset that was refused, or that stopped part way. The message says what happened and what to do.
    /// </summary>
    public sealed class FactoryResetRefusedException : Exception
    {
        /// <summary>
        /// HTTP status for the answer: 400, 409 or 500.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Code, what was done and what failed.
        /// </summary>
        public FactoryResetErrorDetail Detail { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="detail">Detail.</param>
        /// <param name="message">What happened and what to do.</param>
        /// <param name="inner">The failure that stopped the reset, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when detail is null.</exception>
        public FactoryResetRefusedException(int statusCode, FactoryResetErrorDetail detail, string message, Exception? inner = null)
            : base(message, inner)
        {
            StatusCode = statusCode;
            Detail = detail ?? throw new ArgumentNullException(nameof(detail));
        }
    }
}
