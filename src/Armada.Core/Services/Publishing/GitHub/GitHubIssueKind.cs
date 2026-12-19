namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// An issue or pull request, as far as telling them apart needs.
    /// </summary>
    internal sealed class GitHubIssueKind
    {
        public int Number { get; set; }

        public GitHubPosted? PullRequest { get; set; } = null;
    }
}
