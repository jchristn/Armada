namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an entry of a lineage's timeline is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LineageTimelineKindEnum
    {
        /// <summary>A turn of an employee.</summary>
        Turn = 0,
        /// <summary>A mission.</summary>
        Mission = 1,
        /// <summary>A finding.</summary>
        Finding = 2,
        /// <summary>An escalation.</summary>
        Escalation = 3,
        /// <summary>A guard that tripped.</summary>
        Guard = 4,
        /// <summary>An act of a person.</summary>
        HumanAct = 5
    }
}
