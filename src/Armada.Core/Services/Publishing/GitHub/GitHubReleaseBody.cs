namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The body of a release that is written.
    /// </summary>
    internal sealed class GitHubReleaseBody
    {
        public string? TagName { get; set; } = null;

        public string? Name { get; set; } = null;

        public string? Body { get; set; } = null;
    }
}
