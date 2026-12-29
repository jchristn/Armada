namespace Armada.Tui.Ask.Folders
{
    using System;

    /// <summary>
    /// What a drop does, or why it is not accepted.
    /// </summary>
    public sealed class FolderDropPlan
    {
        /// <summary>
        /// The move, or null when it is refused.
        /// </summary>
        public FolderMove? Move { get; } = null;

        /// <summary>
        /// Why it is refused, or null.
        /// </summary>
        public FolderDropRefusalEnum? Refused { get; } = null;

        /// <summary>
        /// Accept.
        /// </summary>
        /// <param name="move">The move.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="move"/> is null.</exception>
        public FolderDropPlan(FolderMove move)
        {
            Move = move ?? throw new ArgumentNullException(nameof(move));
        }

        /// <summary>
        /// Refuse.
        /// </summary>
        /// <param name="refused">Why.</param>
        public FolderDropPlan(FolderDropRefusalEnum refused)
        {
            Refused = refused;
        }
    }
}
