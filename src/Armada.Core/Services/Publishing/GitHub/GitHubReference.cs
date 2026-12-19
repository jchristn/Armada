namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A git reference.
    /// </summary>
    internal sealed class GitHubReference
    {
        public string? Ref { get; set; } = null;

        public GitHubObject? Object { get; set; } = null;
    }
}
