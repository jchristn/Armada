namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A comment that was added to a discussion.
    /// </summary>
    internal sealed class GitHubGraphQlAdded
    {
        public GitHubGraphQlNode? Comment { get; set; } = null;
    }
}
