namespace Armada.Runtimes.Usage
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;

    /// <summary>
    /// The per-runtime variables a usage helper process needs to run as a runtime login (its config directory, with every
    /// inherited credential and selector variable removed), and the Codex arguments that keep its login in the file store.
    /// This mirrors the launch environment for usage probes only; it is to be consolidated with the launch environment
    /// planner so launch and usage share one list.
    /// </summary>
    internal static class UsageLoginEnvironment
    {
        private static readonly string[] _Removed =
        {
            "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "ANTHROPIC_CONFIG_DIR", "CLAUDE_CODE_OAUTH_TOKEN",
            "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY", "CLAUDE_CONFIG_DIR", "CLAUDE_SECURESTORAGE_CONFIG_DIR",
            "OPENAI_API_KEY", "OPENAI_BASE_URL", "CODEX_API_KEY", "CODEX_HOME", "CODEX_ACCESS_TOKEN",
            "GEMINI_API_KEY", "GOOGLE_API_KEY", "GOOGLE_APPLICATION_CREDENTIALS", "GOOGLE_GENAI_USE_VERTEXAI", "GEMINI_CLI_HOME"
        };

        /// <summary>Variables for a helper process running as the login in <paramref name="directory"/>; a null value removes the variable.</summary>
        internal static Dictionary<string, string?> For(AgentRuntimeEnum runtime, string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            Dictionary<string, string?> environment = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string name in _Removed) environment[name] = null;
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    environment["CLAUDE_CONFIG_DIR"] = directory;
                    environment["CLAUDE_SECURESTORAGE_CONFIG_DIR"] = directory;
                    environment["ANTHROPIC_CONFIG_DIR"] = Path.Combine(directory, "anthropic");
                    break;
                case AgentRuntimeEnum.Codex:
                    environment["CODEX_HOME"] = directory;
                    break;
                case AgentRuntimeEnum.Gemini:
                    environment["GEMINI_CLI_HOME"] = directory;
                    break;
                case AgentRuntimeEnum.Antigravity:
                default:
                    break;
            }

            return environment;
        }

        /// <summary>Arguments placed before a Codex subcommand so the login is kept in its directory's file store, never an OS store.</summary>
        internal static List<string> CodexFileStoreArguments()
        {
            return new List<string> { "-c", "cli_auth_credentials_store=\"file\"" };
        }
    }
}
