namespace Armada.Server
{
    using System;

    /// <summary>
    /// Thrown when a host-side runtime login operation (verify, sign-in, discover, adopt, import, API key write) is
    /// requested but this Admiral has no implementation registered. REST answers 503, MCP Unavailable and WebSocket
    /// Unavailable, each with this message.
    /// </summary>
    public class RuntimeLoginOperationsUnavailableException : InvalidOperationException
    {
        /// <summary>
        /// Stable error code carried in error data.
        /// </summary>
        public const string ErrorCode = "RuntimeLoginOperationsUnavailable";

        /// <summary>
        /// The operation that could not run, for example "verify".
        /// </summary>
        public string Operation { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operation">The operation that could not run.</param>
        public RuntimeLoginOperationsUnavailableException(string operation)
            : base("Runtime login " + operation + " is not available on this Admiral: no host-side login operations are registered. Upgrade the Admiral, or sign the login in on its host and verify again later.")
        {
            Operation = operation ?? "operation";
        }
    }
}
