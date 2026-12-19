namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Collections.Generic;

    /// <summary>
    /// The references a ruleset takes in and leaves out.
    /// </summary>
    internal sealed class GitHubRefNames
    {
        public List<string> Include { get; set; } = new List<string>();

        public List<string> Exclude { get; set; } = new List<string>();
    }
}
