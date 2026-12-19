namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a run is given a granted secret (AG-8.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretDeliveryModeEnum
    {
        /// <summary>
        /// The value is in an environment variable of that process alone.
        /// </summary>
        EnvironmentVariable,

        /// <summary>
        /// The value is in a file only the account can read, outside the workspace, removed when the run ends. A variable names its path.
        /// </summary>
        File,

        /// <summary>
        /// The run never sees the value. An Armada tool uses it for the run.
        /// </summary>
        Brokered
    }
}
