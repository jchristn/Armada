namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// Who a ruleset does not bind.
    /// </summary>
    internal sealed class GitHubBypassActor
    {
        public long? ActorId { get; set; } = null;

        public string? ActorType { get; set; } = null;

        public string? BypassMode { get; set; } = null;
    }
}
