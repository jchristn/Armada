namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How far a version moves (AG-8.11).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum VersionBumpEnum
    {
        /// <summary>
        /// Fixes only.
        /// </summary>
        Patch,

        /// <summary>
        /// Features, and nothing that breaks a caller.
        /// </summary>
        Minor,

        /// <summary>
        /// Something that breaks a caller.
        /// </summary>
        Major
    }
}
