namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The answer to one request to remove a dock's worktree.
    /// </summary>
    public class DockRemovalResult
    {
        /// <summary>
        /// What came of the request.
        /// </summary>
        public DockRemovalOutcomeEnum Outcome { get; }

        /// <summary>
        /// Why the worktree is not confirmed removed, or null when it is.
        /// </summary>
        public string? Message { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="outcome">What came of the request.</param>
        /// <param name="message">Why the worktree is not confirmed removed, or null.</param>
        public DockRemovalResult(DockRemovalOutcomeEnum outcome, string? message = null)
        {
            Outcome = outcome;
            Message = message;
        }
    }
}
