namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether the remote stops somebody with push access from moving a branch or a tag (AG-8.19).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RemoteProtectionStateEnum
    {
        /// <summary>The remote refuses it.</summary>
        Protected,

        /// <summary>Anyone with push access can move it.</summary>
        Unprotected,

        /// <summary>Armada could not read the protection, which is not the same as protected.</summary>
        Unknown
    }
}
