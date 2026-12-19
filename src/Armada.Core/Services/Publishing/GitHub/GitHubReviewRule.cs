namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// That a pull request is required.
    /// </summary>
    internal sealed class GitHubReviewRule
    {
        public int? RequiredApprovingReviewCount { get; set; } = null;
    }
}
