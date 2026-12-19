namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A stage of the Release pipeline (AG-8.10), in order.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseStageEnum
    {
        /// <summary>
        /// The release was recorded by hand and runs no pipeline.
        /// </summary>
        None,

        /// <summary>
        /// A Release employee reads what changed and proposes a version.
        /// </summary>
        Prepare,

        /// <summary>
        /// A person approves the version.
        /// </summary>
        ApproveVersion,

        /// <summary>
        /// Armada runs the commands of the vessel at the approved commit and stores what they built.
        /// </summary>
        BuildAndTest,

        /// <summary>
        /// An independent Judge checks the artifacts, the version locations and the changelog.
        /// </summary>
        Verify,

        /// <summary>
        /// A Release employee pushes the verified artifacts.
        /// </summary>
        Publish,

        /// <summary>
        /// Armada asks every registry for the version and its digest, installs it and runs the smoke command.
        /// </summary>
        Confirm,

        /// <summary>
        /// Armada pushes the tag and completes the records.
        /// </summary>
        TagAndNotes,

        /// <summary>
        /// Update work is opened in the repositories that depend on this one.
        /// </summary>
        Propagate,

        /// <summary>
        /// Every stage passed.
        /// </summary>
        Finished
    }
}
