namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Collections.Generic;

    /// <summary>
    /// A set of rules for branches or tags.
    /// </summary>
    internal sealed class GitHubRuleset
    {
        public long Id { get; set; }

        public string? Name { get; set; } = null;

        public string? Target { get; set; } = null;

        public string? Enforcement { get; set; } = null;

        public GitHubRulesetConditions? Conditions { get; set; } = null;

        public List<GitHubRule>? Rules { get; set; } = null;

        public List<GitHubBypassActor>? BypassActors { get; set; } = null;
    }
}
