namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// How a shadow run's voyage is known: an evaluation voyage whose title starts with <see cref="TitlePrefix"/>. The
    /// launch planner gives its missions the command policy Refuse and the harness's read-only mode, and the MCP server
    /// refuses their writing tools.
    /// </summary>
    public static class ShadowRuns
    {
        /// <summary>
        /// Title prefix of a shadow run's voyage.
        /// </summary>
        public const string TitlePrefix = "Shadow run: ";

        /// <summary>
        /// Whether a voyage holds the replays of a shadow run.
        /// </summary>
        /// <param name="voyage">Voyage, or null.</param>
        /// <returns>True for a shadow run's voyage.</returns>
        public static bool IsShadow(Voyage? voyage)
        {
            return voyage != null && voyage.IsEvaluation && voyage.Title.StartsWith(TitlePrefix, StringComparison.Ordinal);
        }
    }
}
