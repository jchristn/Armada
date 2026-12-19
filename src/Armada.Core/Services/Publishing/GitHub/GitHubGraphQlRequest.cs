namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A GraphQL request.
    /// </summary>
    internal sealed class GitHubGraphQlRequest
    {
        public string Query { get; set; } = "";

        public GitHubGraphQlVariables? Variables { get; set; } = null;
    }
}
