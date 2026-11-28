namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the captain target or selection strategy that routed a mission came from, in precedence order: the
    /// mission's own target, the voyage assignment for the mission's persona, the pipeline stage's target, the
    /// persona (priorities, default captain or selection strategy), and the server-wide setting.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CaptainTargetSourceEnum
    {
        /// <summary>The mission's own target, set at dispatch.</summary>
        Mission,
        /// <summary>The voyage captain assignment for the mission's persona.</summary>
        Voyage,
        /// <summary>The pipeline stage the mission was created from.</summary>
        Stage,
        /// <summary>The routing persona: its captain priorities, default captain or selection strategy.</summary>
        Persona,
        /// <summary>The server-wide usage selection setting.</summary>
        Server
    }
}
