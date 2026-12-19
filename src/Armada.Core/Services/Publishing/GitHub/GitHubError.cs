namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The body of a refusal.
    /// </summary>
    internal sealed class GitHubError
    {
        public string? Message { get; set; } = null;
    }
}
