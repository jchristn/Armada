namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The <c>.armada/</c> directory Armada writes into a dock (R17-5.7, R17-5.8): stage artifacts, repository context and
    /// playbooks a captain reads instead of a packed prompt. The whole directory is git-excluded and counts as scratch,
    /// so it is never committed and never blocks a landing.
    /// </summary>
    public static class DockArtifacts
    {
        #region Public-Members

        /// <summary>Worktree-relative root of everything Armada writes into a dock.</summary>
        public const string Root = ".armada";

        /// <summary>The entry added to the dock's git exclude file.</summary>
        public const string ExcludeEntry = Root + "/";

        /// <summary>Directory of the repository context files (project context, style guide, model context, repository instructions).</summary>
        public const string ContextDirectory = Root + "/context";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Worktree-relative path of a stage's diff file, beside its handoff file
        /// (.armada/handoff/&lt;employee&gt;-&lt;mission&gt;.diff).
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <returns>Relative path with forward slashes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when artifact is null.</exception>
        public static string DiffPathFor(HandoffArtifact artifact)
        {
            if (artifact == null) throw new ArgumentNullException(nameof(artifact));
            string handoff = HandoffRenderer.FilePathFor(artifact);
            return handoff.Substring(0, handoff.Length - ".md".Length) + ".diff";
        }

        /// <summary>
        /// Worktree-relative path of a repository context file.
        /// </summary>
        /// <param name="name">File stem, for example "project-context".</param>
        /// <returns>Relative path with forward slashes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when name is null or empty.</exception>
        public static string ContextPathFor(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string safe = new string(name.Trim().ToLowerInvariant().Select(c => Char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
            return ContextDirectory + "/" + (safe.Length == 0 ? "context" : safe) + ".md";
        }

        #endregion
    }
}
