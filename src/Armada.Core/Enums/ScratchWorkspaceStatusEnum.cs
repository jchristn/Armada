namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a scratch workspace stands (AG-6.8).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ScratchWorkspaceStatusEnum
    {
        /// <summary>
        /// Recorded, with no directory yet. The directory is made when the first mission that uses it launches.
        /// </summary>
        Pending,

        /// <summary>
        /// The directory exists on its host.
        /// </summary>
        Ready,

        /// <summary>
        /// The directory was removed. The record stays for history.
        /// </summary>
        Cleaned,

        /// <summary>
        /// The directory could not be made or removed. The record says why.
        /// </summary>
        Failed
    }
}
