namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who chose the employee and captain that run a piece of work (AG-6.5). Recorded on every selection decision and
    /// answered by explain_assignment.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RoutingChooserEnum
    {
        /// <summary>A person named the captain, the target or the tier when they dispatched or restarted the work.</summary>
        Person,
        /// <summary>The employee that dispatched the work chose it under its ChooseCaptain authority.</summary>
        Executive,
        /// <summary>The plan the work came from named it for its slice.</summary>
        Planner,
        /// <summary>Nothing named it: the employee's routing, the pipeline stage or the server's routing chose.</summary>
        Default,
        /// <summary>The ladder moved the work to a stronger captain after a failure (tier-up).</summary>
        Ladder
    }
}
