namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a piece of untrusted text came from (AG-2.28, docs/UNTRUSTED_CONTENT.md). The mark around the text names it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UntrustedSourceEnum
    {
        /// <summary>Title or body of a GitHub issue.</summary>
        GitHubIssue,

        /// <summary>Title or body of a GitHub pull request.</summary>
        GitHubPullRequest,

        /// <summary>Output of a check, test or other command that Armada ran or fetched.</summary>
        CommandOutput,

        /// <summary>A captain's log, which holds whatever its tools printed.</summary>
        CaptainLog,

        /// <summary>A file read from a repository that Armada copies into a prompt.</summary>
        RepositoryFile,

        /// <summary>Facts and evidence stored in a black box entry.</summary>
        BlackBoxEvidence,

        /// <summary>A question, an answer or a message another employee or a person wrote.</summary>
        EmployeeMessage,

        /// <summary>
        /// What the agent behind a remote employee returned (AG-4.13).
        /// </summary>
        RemoteEmployee,

        /// <summary>A page that a tool of Armada's own fetched (AG-6.11).</summary>
        FetchedPage,

        /// <summary>An artifact that no person wrote (AG-6.11).</summary>
        Artifact,

        /// <summary>The result of a Research or Triage stage, which repeats what it read outside (AG-6.11).</summary>
        ResearchResult,

        /// <summary>
        /// A memory note that came from untrusted content (AG-5.1).
        /// </summary>
        MemoryNote,

        /// <summary>The body of a delivery to a trigger's webhook, or an Armada event a trigger passes on (AG-5.7).</summary>
        WebhookPayload,

        /// <summary>A GitHub delivery to a trigger: an issue, pull request, comment, release or workflow run (AG-5.7).</summary>
        GitHubEvent,

        /// <summary>
        /// What somebody wrote in a chat channel that an employee listens to.
        /// </summary>
        ChatMessage
    }
}
