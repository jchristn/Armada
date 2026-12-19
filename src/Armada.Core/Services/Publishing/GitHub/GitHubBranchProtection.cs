namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The protection of a branch, as far as who may move it.
    /// </summary>
    internal sealed class GitHubBranchProtection
    {
        public GitHubReviewRule? RequiredPullRequestReviews { get; set; } = null;

        public GitHubPushRule? Restrictions { get; set; } = null;
    }
}
