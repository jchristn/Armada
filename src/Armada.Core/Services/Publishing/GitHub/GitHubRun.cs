namespace Armada.Core.Services.Publishing.GitHub
{
    using System;

    /// <summary>
    /// A workflow run.
    /// </summary>
    internal sealed class GitHubRun
    {
        public long Id { get; set; }

        public string? HtmlUrl { get; set; } = null;

        public string? HeadSha { get; set; } = null;

        public string? HeadBranch { get; set; } = null;

        public string? Event { get; set; } = null;

        public string? Status { get; set; } = null;

        public string? Conclusion { get; set; } = null;

        public DateTime CreatedAt { get; set; }
    }
}
