namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What GitHub posts to a trigger: the fields Armada reads of issues, pull_request, issue_comment, release and workflow_run deliveries. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookPayload
    {
        [JsonPropertyName("action")]
        public string? Action { get; set; }

        [JsonPropertyName("repository")]
        public GitHubWebhookRepository? Repository { get; set; }

        [JsonPropertyName("issue")]
        public GitHubWebhookItem? Issue { get; set; }

        [JsonPropertyName("pull_request")]
        public GitHubWebhookItem? PullRequest { get; set; }

        [JsonPropertyName("comment")]
        public GitHubWebhookComment? Comment { get; set; }

        [JsonPropertyName("release")]
        public GitHubWebhookRelease? Release { get; set; }

        [JsonPropertyName("workflow_run")]
        public GitHubWebhookWorkflowRun? WorkflowRun { get; set; }

        [JsonPropertyName("sender")]
        public GitHubWebhookUser? Sender { get; set; }
    }
}
