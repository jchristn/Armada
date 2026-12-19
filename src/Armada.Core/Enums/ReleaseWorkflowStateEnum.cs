namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a release that a workflow publishes stands (AG-8.20).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseWorkflowStateEnum
    {
        /// <summary>Recorded before the workflow is started, so a retry knows it may have started.</summary>
        Claimed,

        /// <summary>The workflow was asked to start, or the tag that starts it was pushed.</summary>
        Started,

        /// <summary>The workflow run was found and has not finished.</summary>
        Running,

        /// <summary>The workflow run finished well. The registry is confirmed next.</summary>
        Succeeded,

        /// <summary>The workflow run failed, was cancelled, or could not be started.</summary>
        Failed
    }
}
