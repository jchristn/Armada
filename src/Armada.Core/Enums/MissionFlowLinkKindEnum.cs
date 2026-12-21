namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a mission beside a mission's journey relates to it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MissionFlowLinkKindEnum
    {
        /// <summary>The journey builds on this mission.</summary>
        [EnumMember(Value = "Parent")]
        Parent,

        /// <summary>This mission builds on the journey.</summary>
        [EnumMember(Value = "Child")]
        Child,

        /// <summary>Another slice of the plan that the journey belongs to, or that it made.</summary>
        [EnumMember(Value = "Slice")]
        Slice
    }
}
