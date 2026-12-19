namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A release that is on GitHub.
    /// </summary>
    internal sealed class GitHubReleaseFound
    {
        public long Id { get; set; }

        public string? Name { get; set; } = null;

        public string? Body { get; set; } = null;
    }
}
