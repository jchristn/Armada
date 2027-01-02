namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What came of asking a dock's host to remove its worktree. Only <see cref="Removed"/> frees the dock.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DockRemovalOutcomeEnum
    {
        /// <summary>
        /// The host confirmed that the worktree is gone.
        /// </summary>
        Removed,

        /// <summary>
        /// The dock's Harbor is not connected, so it was not asked.
        /// </summary>
        NotConnected,

        /// <summary>
        /// The host declined without trying, for example because a job still runs in the worktree.
        /// </summary>
        Refused,

        /// <summary>
        /// The host tried, and the worktree is still there.
        /// </summary>
        Failed,

        /// <summary>
        /// The Harbor was asked and did not answer, so the worktree may or may not be there.
        /// </summary>
        NoAnswer
    }
}
