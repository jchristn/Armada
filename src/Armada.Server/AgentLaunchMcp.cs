namespace Armada.Server
{
    using System;

    /// <summary>
    /// The MCP servers a launch connects its process to: today Armada's own, on the Admiral's listener. Further tool servers
    /// belong here.
    /// </summary>
    internal sealed class AgentLaunchMcp
    {
        /// <summary>Port of the Admiral's MCP listener.</summary>
        public int Port { get; init; } = 0;

        /// <summary>
        /// Host the Admiral's MCP listener is reached at from the Admiral host. A Harbor uses the URL it was given in the
        /// handshake instead.
        /// </summary>
        public string Host { get; init; } = "localhost";

        /// <summary>
        /// Mission-scoped token that binds the connection to the mission's owner, so the captain does not rely on the
        /// unauthenticated loopback identity (O-20, O-04); null when no token is minted. Never log it.
        /// </summary>
        public string? SessionToken { get; init; } = null;

        /// <summary>
        /// Whether the process runs in a configuration scoped to this launch. A CLI on the Admiral host always does when it
        /// has a token, because that is how the token reaches it.
        /// </summary>
        public bool Isolate { get; init; } = false;

        /// <summary>
        /// Whether full isolation (IsolateCaptainLaunch) carries the token; otherwise it is bound per invocation.
        /// </summary>
        public bool TokenWithFullIsolation { get; init; } = false;

        /// <summary>
        /// The connection, with the token redacted.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            return Host + ":" + Port
                + ", token " + (String.IsNullOrEmpty(SessionToken) ? "none" : AgentLaunchEnvironment.Redacted)
                + (Isolate ? ", isolated" : String.Empty);
        }
    }
}
