namespace Armada.Server.WebSocket
{
    using System;

    /// <summary>
    /// The credential a socket signed in with, as the one request header that carries it. Held in memory for the life of the
    /// socket: it is checked again before each command and goes on the command's request. Never logged.
    /// </summary>
    public sealed class WebSocketClientCredential
    {
        #region Public-Members

        /// <summary>
        /// Header: Authorization or X-Token.
        /// </summary>
        public string HeaderName { get; }

        /// <summary>
        /// Header value.
        /// </summary>
        public string HeaderValue { get; }

        /// <summary>
        /// Value for the Authorization header, or null.
        /// </summary>
        public string? AuthorizationHeader
        {
            get { return HeaderName == _Authorization ? HeaderValue : null; }
        }

        /// <summary>
        /// Value for the X-Token header, or null.
        /// </summary>
        public string? TokenHeader
        {
            get { return HeaderName == _Token ? HeaderValue : null; }
        }

        #endregion

        #region Private-Members

        private const string _Authorization = "Authorization";
        private const string _Token = "X-Token";

        #endregion

        #region Constructors-and-Factories

        private WebSocketClientCredential(string headerName, string headerValue)
        {
            HeaderName = headerName;
            HeaderValue = headerValue;
        }

        /// <summary>
        /// A credential of the Authorization header.
        /// </summary>
        /// <param name="value">Header value.</param>
        /// <returns>The credential.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the value is empty.</exception>
        public static WebSocketClientCredential FromAuthorization(string value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
            return new WebSocketClientCredential(_Authorization, value);
        }

        /// <summary>
        /// A credential of the X-Token header.
        /// </summary>
        /// <param name="value">Header value.</param>
        /// <returns>The credential.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the value is empty.</exception>
        public static WebSocketClientCredential FromToken(string value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
            return new WebSocketClientCredential(_Token, value);
        }

        #endregion
    }
}
