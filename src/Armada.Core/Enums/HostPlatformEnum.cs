namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Operating system of a host that runs captains (the Admiral host or a Harbor).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HostPlatformEnum
    {
        /// <summary>Not yet reported by the host.</summary>
        Unknown,
        /// <summary>macOS.</summary>
        MacOs,
        /// <summary>Windows.</summary>
        Windows,
        /// <summary>Linux, including a WSL distribution.</summary>
        Linux
    }
}
