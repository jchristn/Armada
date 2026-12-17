namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Whether a request that comes through the remote-access Proxy may reach the Admiral's API.
    /// </summary>
    public sealed class RelayedRouteDecision
    {
        #region Public-Members

        /// <summary>
        /// Whether the request may be carried out.
        /// </summary>
        public bool Allowed { get; }

        /// <summary>
        /// HTTP status: 200 when allowed, 400 for a malformed or non-API path, 403 for a refused route.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Why it was refused, or null when allowed.
        /// </summary>
        public string? Message { get; }

        /// <summary>
        /// The canonical path that was evaluated, or null when refused.
        /// </summary>
        public string? CanonicalPath { get; }

        #endregion

        #region Constructors-and-Factories

        private RelayedRouteDecision(bool allowed, int statusCode, string? message, string? canonicalPath)
        {
            Allowed = allowed;
            StatusCode = statusCode;
            Message = message;
            CanonicalPath = canonicalPath;
        }

        /// <summary>
        /// An allowed request.
        /// </summary>
        /// <param name="canonicalPath">The canonical path that was evaluated.</param>
        /// <returns>The decision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the path is null or empty.</exception>
        public static RelayedRouteDecision Allow(string canonicalPath)
        {
            if (String.IsNullOrEmpty(canonicalPath)) throw new ArgumentNullException(nameof(canonicalPath));
            return new RelayedRouteDecision(true, 200, null, canonicalPath);
        }

        /// <summary>
        /// A refused request.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <param name="message">Why.</param>
        /// <returns>The decision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the message is null or empty.</exception>
        public static RelayedRouteDecision Refuse(int statusCode, string message)
        {
            if (String.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));
            return new RelayedRouteDecision(false, statusCode, message, null);
        }

        #endregion
    }
}
