namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Raised when a dock cannot be deleted yet because its worktree is not confirmed removed. The dock stays recorded as
    /// Reclaiming, and the removal is tried again.
    /// </summary>
    public class DockReleasePendingException : InvalidOperationException
    {
        /// <summary>
        /// Dock id.
        /// </summary>
        public string DockId { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="dockId">Dock id.</param>
        /// <param name="message">Human-readable message.</param>
        public DockReleasePendingException(string dockId, string message)
            : base(message)
        {
            DockId = dockId ?? String.Empty;
        }
    }
}
