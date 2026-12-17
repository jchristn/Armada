namespace Armada.Server.WebSocket
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The reply to one command: the frame to send and, for a <c>command.error</c>, its code.
    /// </summary>
    internal sealed class WebSocketCommandReply
    {
        /// <summary>
        /// Frame to send.
        /// </summary>
        internal string Frame { get; }

        /// <summary>
        /// Error code, or null when the command succeeded.
        /// </summary>
        internal WebSocketCommandErrorCodeEnum? Code { get; }

        internal WebSocketCommandReply(string frame, WebSocketCommandErrorCodeEnum? code = null)
        {
            Frame = frame ?? throw new ArgumentNullException(nameof(frame));
            Code = code;
        }
    }
}
