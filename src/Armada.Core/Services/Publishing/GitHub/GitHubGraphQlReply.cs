namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Collections.Generic;

    /// <summary>
    /// A GraphQL answer to either discussion call.
    /// </summary>
    internal sealed class GitHubGraphQlReply
    {
        public GitHubGraphQlData? Data { get; set; } = null;

        public List<GitHubError>? Errors { get; set; } = null;
    }
}
