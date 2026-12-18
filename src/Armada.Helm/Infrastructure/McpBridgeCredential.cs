namespace Armada.Helm.Infrastructure
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// The one credential <c>armada mcp stdio</c> sends. A process Armada started has <see cref="RunTokenVariable"/> in its
    /// environment, and the bridge then uses that value and nothing else: an employee never acts as the person whose entry
    /// started the bridge, also when the run was given no token at all.
    /// </summary>
    public sealed class McpBridgeCredential
    {
        /// <summary>
        /// Environment variable with the run token, which Armada sets, empty or not, on every process it starts.
        /// </summary>
        public const string RunTokenVariable = CaptainThreadMcpPlanner.TokenEnvironmentVariable;

        /// <summary>
        /// Environment variable with the MCP URL that goes with the run token.
        /// </summary>
        public const string RunUrlVariable = CaptainThreadMcpPlanner.UrlEnvironmentVariable;

        /// <summary>
        /// HTTP header the credential is sent in.
        /// </summary>
        public string HeaderName { get; }

        /// <summary>
        /// Value of the header.
        /// </summary>
        public string HeaderValue { get; }

        /// <summary>
        /// Whether this is the token of a run.
        /// </summary>
        public bool IsRunToken { get; }

        private McpBridgeCredential(string headerName, string headerValue, bool isRunToken)
        {
            HeaderName = headerName;
            HeaderValue = headerValue;
            IsRunToken = isRunToken;
        }

        /// <summary>
        /// Choose the credential.
        /// </summary>
        /// <param name="runToken">Value of <see cref="RunTokenVariable"/>: null when the variable is not set, empty when a run has no token.</param>
        /// <param name="given">Token given with --token or ARMADA_TOKEN, or null.</param>
        /// <param name="stored">Harness token stored by armada mcp install, or null.</param>
        /// <param name="serverUrl">Base URL of the Admiral, for the messages.</param>
        /// <returns>The credential.</returns>
        /// <exception cref="AdmiralTargetException">There is no credential this bridge may use.</exception>
        public static McpBridgeCredential Select(string? runToken, string? given, string? stored, string serverUrl)
        {
            if (runToken != null)
            {
                if (String.IsNullOrWhiteSpace(runToken))
                    throw new AdmiralTargetException(AdmiralTargetErrorEnum.MissingToken, "Armada started this process without a run token, so it has no Armada tools. The harness token of this machine is not used in its place.", "mcp stdio");
                return new McpBridgeCredential("X-Token", runToken.Trim(), true);
            }

            if (!String.IsNullOrWhiteSpace(given))
            {
                if (CredentialTokens.IsSession(given))
                    throw new AdmiralTargetException(AdmiralTargetErrorEnum.MissingToken, "--token holds your own sign-in, which the MCP endpoint refuses. Give it a harness token (armada token create --kind harness --name <name>), or run: armada mcp install", "mcp stdio");
                return Bearer(given);
            }

            if (!String.IsNullOrWhiteSpace(stored)) return Bearer(stored);
            throw new AdmiralTargetException(AdmiralTargetErrorEnum.MissingToken, "There is no harness token for " + serverUrl + " on this machine. Run: armada mcp install", "mcp stdio");
        }

        private static McpBridgeCredential Bearer(string token)
        {
            return new McpBridgeCredential("Authorization", "Bearer " + token.Trim(), false);
        }
    }
}
