namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a scratch workspace serves (AG-6.8).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ScratchWorkspaceKindEnum
    {
        /// <summary>
        /// One mission or one lineage's stages. Kept for the retention period after its lineage closes, then cleaned.
        /// </summary>
        Mission,

        /// <summary>
        /// An employee's own working directory that survives between missions. It has a size cap and no expiry.
        /// </summary>
        Persistent,

        /// <summary>
        /// The empty directory a mission of workspace kind None starts in. Nobody browses it, and it is cleaned when the mission ends.
        /// </summary>
        Ephemeral
    }
}
