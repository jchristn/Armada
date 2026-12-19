namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The repository of a discussion.
    /// </summary>
    internal sealed class GitHubGraphQlRepository
    {
        public GitHubGraphQlNode? Discussion { get; set; } = null;
    }
}
