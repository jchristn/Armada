namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A kind of work that a freeze holds or stops.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FreezableWorkKindEnum
    {
        /// <summary>
        /// A mission.
        /// </summary>
        Mission,

        /// <summary>
        /// A turn of an employee.
        /// </summary>
        Turn,

        /// <summary>
        /// A check run.
        /// </summary>
        CheckRun,

        /// <summary>
        /// A fleet action run.
        /// </summary>
        FleetActionRun,

        /// <summary>
        /// A model evaluation battery run.
        /// </summary>
        BatteryRun,

        /// <summary>
        /// A planning session.
        /// </summary>
        PlanningSession,

        /// <summary>
        /// An objective refinement session.
        /// </summary>
        RefinementSession
    }
}
