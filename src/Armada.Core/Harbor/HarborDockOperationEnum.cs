namespace Armada.Core.Harbor
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a <see cref="HarborDockRequest"/> asks the Harbor to do with a mission dock on its host.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborDockOperationEnum
    {
        /// <summary>
        /// Report where the vessel's repository is on the Harbor host (a mapped or discovered checkout, or the Harbor's
        /// own clone), without creating anything. Used by routing to choose a Harbor that can serve the vessel.
        /// </summary>
        [EnumMember(Value = "Resolve")]
        Resolve,

        /// <summary>
        /// Create the dock: find or clone the repository, fetch, create the mission branch, and add a git worktree for
        /// it under the Harbor's docks directory.
        /// </summary>
        [EnumMember(Value = "Provision")]
        Provision,

        /// <summary>
        /// Remove the dock's worktree (git worktree remove, then prune) and its directory.
        /// </summary>
        [EnumMember(Value = "Reclaim")]
        Reclaim,

        /// <summary>
        /// Create a scratch workspace directory, named by DockName, under the Harbor's docks folder (AG-6.8).
        /// </summary>
        [EnumMember(Value = "ProvisionScratch")]
        ProvisionScratch,

        /// <summary>
        /// Remove the scratch workspace directory at WorktreePath (AG-6.8).
        /// </summary>
        [EnumMember(Value = "ReclaimScratch")]
        ReclaimScratch,

        /// <summary>
        /// Report the bytes under the scratch workspace directory at WorktreePath (AG-6.28).
        /// </summary>
        [EnumMember(Value = "MeasureScratch")]
        MeasureScratch,

        /// <summary>Ask whether links answer (HarborProtocol.LinkCheckCapability).</summary>
        [EnumMember(Value = "CheckLinks")]
        CheckLinks
    }
}
