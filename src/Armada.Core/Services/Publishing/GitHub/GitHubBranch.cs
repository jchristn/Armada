namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A branch: where it points and whether it is protected.
    /// </summary>
    internal sealed class GitHubBranch
    {
        public string? Name { get; set; } = null;

        public GitHubObject? Commit { get; set; } = null;

        public bool Protected { get; set; }
    }
}
