namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What started the work a row records.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WorkTriggerKindEnum
    {
        /// <summary>A person: a message, a dispatch or any other act of their own.</summary>
        Person,

        /// <summary>An employee, acting under its own authority.</summary>
        Employee,

        /// <summary>A standing order that came due.</summary>
        StandingOrder,

        /// <summary>A trigger that received an event from inside or outside.</summary>
        Event,

        /// <summary>A task that arrived from a peer.</summary>
        RemoteTask,

        /// <summary>Armada itself: upkeep that nobody asked for.</summary>
        System,

        /// <summary>Not known. The row is from before 2.0.0 and names nobody.</summary>
        Unattributed
    }
}
