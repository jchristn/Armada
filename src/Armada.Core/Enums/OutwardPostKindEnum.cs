namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an outward post is (AG-8.18).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OutwardPostKindEnum
    {
        /// <summary>A comment on an issue.</summary>
        IssueComment,

        /// <summary>A comment on a pull request.</summary>
        PullRequestComment,

        /// <summary>The notes of a release.</summary>
        ReleaseNotes,

        /// <summary>A reply in a discussion.</summary>
        DiscussionReply
    }
}
