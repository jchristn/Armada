namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the git host says about a pull request.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PullRequestStateEnum
    {
        /// <summary>The host did not answer, or said something else. Nothing follows from it.</summary>
        Unknown,

        /// <summary>It is open.</summary>
        Open,

        /// <summary>It was closed without merging.</summary>
        Closed,

        /// <summary>It was merged.</summary>
        Merged
    }
}
