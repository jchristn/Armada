namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a mission without a dock is told about where it works (AG-6.7).
    /// </summary>
    public static class WorkspaceBrief
    {
        /// <summary>
        /// The workspace section of the mission instructions: empty for a dock.
        /// </summary>
        /// <param name="kind">Workspace kind.</param>
        /// <returns>Markdown, or empty.</returns>
        public static string Section(WorkspaceKindEnum kind)
        {
            switch (kind)
            {
                case WorkspaceKindEnum.Scratch:
                    return "## Workspace\n\n"
                        + "This mission works in a scratch directory, not a repository. There is no branch, nothing to commit or push, and nothing lands.\n"
                        + "- Keep working files in the current directory. A later stage of the same work continues in it.\n"
                        + "- Hand over results with `put_artifact` (name, text or base64 content) and name the artifact ids in your result.\n"
                        + "- Read artifacts you were given with `get_artifact`.\n"
                        + "- The directory is deleted some days after the work closes, so a file that must last is an artifact.\n";
                case WorkspaceKindEnum.None:
                    return "## Workspace\n\n"
                        + "This mission needs no files. It runs in an empty temporary directory that is deleted as soon as it ends.\n"
                        + "There is no repository, nothing to commit or push, and nothing lands. Answer with your result; hand over any file with `put_artifact`.\n";
                default:
                    return String.Empty;
            }
        }
    }
}
