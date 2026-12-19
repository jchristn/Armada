namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What Armada knows of a registry key (AG-8.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RegistryKeyStateEnum
    {
        /// <summary>
        /// It was not used yet.
        /// </summary>
        Unknown,

        /// <summary>
        /// The registry accepted it the last time it was used.
        /// </summary>
        Good,

        /// <summary>
        /// The registry refused it during a publish. Replace the value.
        /// </summary>
        Suspect
    }
}
