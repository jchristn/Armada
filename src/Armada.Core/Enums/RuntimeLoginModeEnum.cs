namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a runtime login authenticates its harness.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginModeEnum
    {
        /// <summary>Use whatever the host user is signed into in the harness's default location (1.5.0 behavior).</summary>
        HostDefault,
        /// <summary>A subscription sign-in kept in the login's own config directory on its host.</summary>
        ConfigDirectory,
        /// <summary>An API key kept on the login's host inside the login's config directory.</summary>
        ApiKey
    }
}
