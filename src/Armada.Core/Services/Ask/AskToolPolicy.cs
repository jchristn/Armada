namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;

    /// <summary>
    /// The Ask Armada approval policy, read from the declarations in <see cref="McpToolAuthorizationRegistry"/>. A conversation's
    /// captain may call a tool of the Read class without approval. Every other tool changes something: it runs when the authority
    /// of the executive covers it, and becomes a proposal when it does not.
    /// A tool with no declaration is gated. A tool for people only is refused, and a tool for runs only skips the gate.
    /// </summary>
    public static class AskToolPolicy
    {
        #region Public-Members

        /// <summary>
        /// Prefix Claude Code puts in front of tools of the MCP server registered as "armada".
        /// </summary>
        public const string ClaudeToolPrefix = "mcp__armada__";

        /// <summary>
        /// Read-only tools (never prompt), sorted.
        /// </summary>
        public static IReadOnlyList<string> ReadOnlyTools => McpToolAuthorizationRegistry.GetDeclaredTools().Where(IsReadOnly).OrderBy(t => t, StringComparer.Ordinal).ToList();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a tool is declared as a read.
        /// </summary>
        /// <param name="toolName">Tool name (an MCP-client prefix such as mcp__armada__ is ignored).</param>
        /// <returns>True when the tool never needs approval.</returns>
        public static bool IsReadOnly(string? toolName)
        {
            return Find(toolName)?.ActionClass == ToolActionClassEnum.Read;
        }

        /// <summary>
        /// Whether a conversation-scoped call of the tool runs without becoming a proposal and without the read-only check
        /// (the CLI permission prompt tool, which is answered by an approver).
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>True when exempt from the Ask gate.</returns>
        public static bool IsGateExempt(string? toolName)
        {
            ToolAudienceEnum? audience = Find(toolName)?.Audience;
            return audience == ToolAudienceEnum.RunsOnly || audience == ToolAudienceEnum.Holder;
        }

        /// <summary>
        /// Whether a conversation-scoped call of the tool is refused outright and never proposed, because the tool is for people
        /// only: approvals, conversations, and command permission rules and policies.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>True when refused in conversations.</returns>
        public static bool IsThreadForbidden(string? toolName)
        {
            return Find(toolName)?.Audience == ToolAudienceEnum.PeopleOnly;
        }

        /// <summary>
        /// Strip an MCP-client prefix (mcp__armada__) from a tool name.
        /// </summary>
        /// <param name="toolName">Tool name as reported by a runtime.</param>
        /// <returns>The bare Armada tool name; empty when null.</returns>
        public static string NormalizeToolName(string? toolName)
        {
            if (String.IsNullOrWhiteSpace(toolName)) return String.Empty;
            string trimmed = toolName.Trim();
            if (trimmed.StartsWith(ClaudeToolPrefix, StringComparison.Ordinal)) trimmed = trimmed.Substring(ClaudeToolPrefix.Length);
            return trimmed;
        }

        #endregion

        #region Private-Methods

        private static AuthorizationRequirement? Find(string? toolName)
        {
            return McpToolAuthorizationRegistry.TryGet(NormalizeToolName(toolName), out AuthorizationRequirement? requirement) ? requirement : null;
        }

        #endregion
    }
}
