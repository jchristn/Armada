namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// Who may push to a branch.
    /// </summary>
    internal sealed class GitHubPushRule
    {
        public string? Url { get; set; } = null;
    }
}
