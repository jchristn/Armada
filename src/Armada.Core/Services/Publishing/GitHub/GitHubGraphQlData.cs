namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The data of that answer.
    /// </summary>
    internal sealed class GitHubGraphQlData
    {
        public GitHubGraphQlRepository? Repository { get; set; } = null;

        [System.Text.Json.Serialization.JsonPropertyName("addDiscussionComment")]
        public GitHubGraphQlAdded? AddDiscussionComment { get; set; } = null;
    }
}
