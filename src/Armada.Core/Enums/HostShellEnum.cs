namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Shell a generated command is written for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HostShellEnum
    {
        /// <summary>bash or zsh.</summary>
        Posix,
        /// <summary>PowerShell.</summary>
        PowerShell,
        /// <summary>Windows Command Prompt.</summary>
        Cmd
    }
}
