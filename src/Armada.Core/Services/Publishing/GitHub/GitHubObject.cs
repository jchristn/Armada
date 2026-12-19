namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A git object.
    /// </summary>
    internal sealed class GitHubObject
    {
        public string? Sha { get; set; } = null;

        public string? Type { get; set; } = null;
    }
}
