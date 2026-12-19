namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Collections.Generic;

    /// <summary>
    /// A page of workflow runs.
    /// </summary>
    internal sealed class GitHubRuns
    {
        public List<GitHubRun> WorkflowRuns { get; set; } = new List<GitHubRun>();
    }
}
