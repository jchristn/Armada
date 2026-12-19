namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings shared by the <c>armada a2a</c> commands that call an agent.
    /// </summary>
    public class A2ASettings : OutputSettings
    {
        /// <summary>
        /// Bearer token for an agent that is not the target Admiral.
        /// </summary>
        [Description("Bearer token for an agent that is not the target Admiral (the target's own credential is never sent elsewhere)")]
        [CommandOption("--agent-token <TOKEN>")]
        public string? AgentToken { get; set; }

        /// <summary>
        /// Request timeout in seconds.
        /// </summary>
        [Description("Request timeout in seconds (default 120)")]
        [CommandOption("--timeout <SECONDS>")]
        [DefaultValue(120)]
        public int TimeoutSeconds { get; set; } = 120;
    }
}
