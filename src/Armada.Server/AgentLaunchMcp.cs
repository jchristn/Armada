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
        /// Value of the run token, which makes the process the mission's employee on Armada's MCP endpoint; null when no
        /// token was minted. Never log it.
        /// </summary>
        public string? SessionToken { get; init; } = null;

        /// <summary>
        /// Id (rtk_) of the run token, or null. Safe to log.
        /// </summary>
        public string? RunTokenId { get; init; } = null;

        /// <summary>
        /// The connection, with the token redacted.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            return Host + ":" + Port
                + ", token " + (String.IsNullOrEmpty(SessionToken) ? "none" : AgentLaunchEnvironment.Redacted);
        }
    }
}
