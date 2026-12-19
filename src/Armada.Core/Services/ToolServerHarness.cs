namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What each harness can do with a tool server for one run (AG-6.10, the AG-0.17 harness table in docs/CAPTAINS.md).
    /// </summary>
    public static class ToolServerHarness
    {
        /// <summary>
        /// Why a harness cannot give a tool server its secrets and keep them out of the rest of the run, or null when it can
        /// (AG-8.5).
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <param name="server">A server that needs secrets.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        public static string? RefuseSecrets(AgentRuntimeEnum runtime, ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(server);
            // Claude Code and Gemini read them from a private file of the run. The others start a stdio server through a private
            // script, so what is left are the headers of an HTTP server.
            if (server.Headers.Count == 0) return null;
            switch (runtime)
            {
                // Codex reads a header from a variable that its shell commands do not inherit.
                case AgentRuntimeEnum.Codex:
                    return null;
                case AgentRuntimeEnum.Mux:
                    return server.Headers.Count == 1 ? null : "Mux sends one header to a tool server, and this one needs " + server.Headers.Count;
                // Their configuration is a file in the workspace or a variable: a value there reaches every command of the run.
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Pi:
                    return runtime + " cannot send a secret header without giving the secret to the whole run. Use a stdio server, or a captain of another harness";
                case AgentRuntimeEnum.Antigravity:
                default:
                    return null;
            }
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
