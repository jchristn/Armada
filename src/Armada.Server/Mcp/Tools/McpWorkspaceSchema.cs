namespace Armada.Server.Mcp.Tools
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Input schema fragments for where a mission works (AG-6.7, AG-6.8), shared by the tools that dispatch.
    /// </summary>
    internal static class McpWorkspaceSchema
    {
        /// <summary>
        /// The workspaceKind property.
        /// </summary>
        /// <returns>Schema.</returns>
        internal static object Kind()
        {
            return new { type = "string", @enum = Enum.GetNames<WorkspaceKindEnum>(), description = "Where the work runs: Dock (default, a worktree of the vessel), Scratch (a plain directory Armada makes; nothing lands) or None (no files; nothing lands)" };
        }

        /// <summary>
        /// The workspace property.
        /// </summary>
        /// <returns>Schema.</returns>
        internal static object Request()
        {
            return new
            {
                type = "object",
                description = "What a Scratch workspace starts with (workspaceKind Scratch only). Omit for an empty directory",
                properties = new
                {
                    template = new { type = "string", description = "Name of a template directory an administrator keeps under scratch-templates in the Admiral's data directory. Never a path" },
                    seedArtifactIds = new { type = "array", items = new { type = "string" }, description = "Artifacts (atf_ prefix) to place in the directory" },
                    persistent = new { type = "boolean", description = "Use the employee's own workspace, which survives between missions. Needs an employee" }
                }
            };
        }
    }
}
