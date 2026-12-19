namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A discussion or a comment in one.
    /// </summary>
    internal sealed class GitHubGraphQlNode
    {
        public string? Id { get; set; } = null;

        public string? Url { get; set; } = null;
    }
}
