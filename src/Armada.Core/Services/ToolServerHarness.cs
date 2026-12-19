namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// What each harness can do with a tool server for one run (AG-6.10, the AG-0.17 harness table in docs/CAPTAINS.md).
    /// </summary>
    public static class ToolServerHarness
    {
        /// <summary>
        /// Whether a harness takes the variables and headers of one tool server from a configuration that is private to the run.
        /// Codex takes them from its own environment only, where its shell commands read them too, and Cursor and Pi from a file in
        /// the working directory.
        /// </summary>
        /// <param name="runtime">Harness.</param>
        /// <returns>True when it does.</returns>
        public static bool CanCarrySecrets(AgentRuntimeEnum runtime)
        {
            return runtime == AgentRuntimeEnum.ClaudeCode || runtime == AgentRuntimeEnum.Gemini || runtime == AgentRuntimeEnum.OpenCode;
        }

        /// <summary>
        /// Whether a run of the runtime can be given extra MCP servers of its own.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True when it can.</returns>
        public static bool CanCarry(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                    return true;
                // agy reads MCP servers only from its profile, ApiEndpoint talks to Armada's tools alone, and what a Custom
                // runtime reads is not known.
                case AgentRuntimeEnum.Antigravity:
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    return false;
            }
        }

        /// <summary>
        /// Whether a run of the runtime can be kept to a server's allowed tools: by a list of tools to include (Codex, Gemini)
        /// or, when the probe knows the rest, a list to leave out (Claude Code).
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <param name="knowsDenied">Whether the tools to leave out are known.</param>
        /// <returns>True when it can.</returns>
        public static bool CanFilterTools(AgentRuntimeEnum runtime, bool knowsDenied)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                    return true;
                case AgentRuntimeEnum.ClaudeCode:
                    return knowsDenied;
                case AgentRuntimeEnum.Antigravity:
                default:
                    return false;
            }
        }
    }
}
