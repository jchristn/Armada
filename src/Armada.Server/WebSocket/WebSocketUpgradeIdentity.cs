namespace Armada.Server.WebSocket
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// What a WebSocket upgrade was accepted with, kept from the check before the handshake to the open socket.
    /// </summary>
    internal sealed class WebSocketUpgradeIdentity
    {
        /// <summary>
        /// Identity.
        /// </summary>
        internal AuthContext Auth { get; }

        /// <summary>
        /// Credential, or null when the host names no header for it.
        /// </summary>
        internal WebSocketClientCredential? Credential { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="auth">Identity.</param>
        /// <param name="credential">Credential.</param>
        internal WebSocketUpgradeIdentity(AuthContext auth, WebSocketClientCredential? credential)
        {
            Auth = auth ?? throw new ArgumentNullException(nameof(auth));
            Credential = credential;
        }
    }
}
