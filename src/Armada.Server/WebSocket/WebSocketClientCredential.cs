namespace Armada.Server.WebSocket
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The credential a socket signed in with, as the one request header that carries it. Held in memory for the life of the
    /// socket: it is checked again before each command and goes on the command's request. Never logged.
    /// </summary>
    public sealed class WebSocketClientCredential
    {
        #region Public-Members

        /// <summary>
        /// Header: Authorization, X-Token or X-Api-Key.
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

        /// <summary>
        /// Value for the X-Api-Key header, or null.
        /// </summary>
        public string? ApiKeyHeader
        {
            get { return HeaderName == _ApiKey ? HeaderValue : null; }
        }

        #endregion

        #region Private-Members

        private const string _Authorization = "Authorization";
        private const string _Token = "X-Token";
        private const string _ApiKey = "X-Api-Key";

        #endregion

        #region Constructors-and-Factories

        private WebSocketClientCredential(string headerName, string headerValue)
        {
            HeaderName = headerName;
            HeaderValue = headerValue;
        }

        /// <summary>
        /// Keep the one of the presented headers that the authentication accepted.
        /// </summary>
        /// <param name="auth">Accepted identity.</param>
        /// <param name="authorizationHeader">Authorization header presented.</param>
        /// <param name="tokenHeader">X-Token header presented.</param>
        /// <param name="apiKeyHeader">X-Api-Key header presented.</param>
        /// <returns>The credential, or null when the method that accepted it has no header here.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="auth"/> is null.</exception>
        public static WebSocketClientCredential? From(AuthContext auth, string? authorizationHeader, string? tokenHeader, string? apiKeyHeader)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            switch (auth.AuthMethod)
            {
                case "Bearer": return String.IsNullOrEmpty(authorizationHeader) ? null : new WebSocketClientCredential(_Authorization, authorizationHeader);
                case "Session": return String.IsNullOrEmpty(tokenHeader) ? null : new WebSocketClientCredential(_Token, tokenHeader);
                case "ApiKey": return String.IsNullOrEmpty(apiKeyHeader) ? null : new WebSocketClientCredential(_ApiKey, apiKeyHeader);
                default: return null;
            }
        }

        #endregion
    }
}
