namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How long consult_employee may hold the asker's tool call: 90 seconds, or less where the asker's harness gives up on a
    /// silent call sooner. The limits were measured in AG-0.17 and stand in docs/CAPTAINS.md under Harness limits.
    /// </summary>
    public static class ConsultWaits
    {
        /// <summary>
        /// The longest wait.
        /// </summary>
        public static readonly TimeSpan Longest = TimeSpan.FromSeconds(90);

        /// <summary>
        /// The wait for a harness that ends a silent call at 60 seconds, or whose limit is not known.
        /// </summary>
        public static readonly TimeSpan Short = TimeSpan.FromSeconds(50);

        /// <summary>
        /// The wait for an asker.
        /// </summary>
        /// <param name="runtime">Runtime of the asking run, or null when it is not known.</param>
        /// <returns>The wait.</returns>
        public static TimeSpan For(AgentRuntimeEnum? runtime)
        {
            switch (runtime)
            {
                // 300 seconds, 600 seconds, no limit within 900 seconds, 180 seconds and 100 seconds.
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Antigravity:
                case AgentRuntimeEnum.ApiEndpoint:
                    return Longest;
                // Mux and pi end the call at 60 seconds, and so does Claude Code when the server sends nothing at all.
                default:
                    return Short;
            }
        }
    }
}
