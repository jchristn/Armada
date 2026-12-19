namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A comment or a release that GitHub wrote.
    /// </summary>
    internal sealed class GitHubPosted
    {
        public long Id { get; set; }

        public string? HtmlUrl { get; set; } = null;
    }
}
