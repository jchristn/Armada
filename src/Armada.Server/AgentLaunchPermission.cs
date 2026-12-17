namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a launch's process may do without asking, and who answers when it asks.
    /// </summary>
    internal sealed class AgentLaunchPermission
    {
        /// <summary>Effective policy, after fallback.</summary>
        public CliPermissionPolicyEnum Policy { get; init; } = CliPermissionPolicyEnum.Refuse;

        /// <summary>Seconds a permission prompt may wait.</summary>
        public int PromptTimeoutSeconds { get; init; } = 0;

        /// <summary>
        /// Answers an in-process API endpoint captain's prompt (tool, arguments JSON, cancellation); null without a
        /// permission service. CLI runtimes prompt through Armada's MCP tool instead.
        /// </summary>
        public Func<string, string, CancellationToken, Task<CliPermissionPromptOutcome>>? InProcessPrompt { get; init; } = null;

        /// <summary>
        /// The policy and prompt timeout.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            return Policy + (Policy == CliPermissionPolicyEnum.ApproveInArmada ? " within " + PromptTimeoutSeconds + " s" : String.Empty);
        }
    }
}
