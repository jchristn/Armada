namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a trigger starts when it fires (AG-5.7, AG-5.8).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerTargetKindEnum
    {
        /// <summary>
        /// A wake of one standing order, through the wake scheduler.
        /// </summary>
        StandingOrder,

        /// <summary>
        /// A wake of one employee.
        /// </summary>
        Employee,

        /// <summary>
        /// A fixed dispatch of one pipeline at one vessel, for work that needs no judgement.
        /// </summary>
        Pipeline,

        /// <summary>
        /// An intake rule: create or update an objective, file a message, or wake an employee.
        /// </summary>
        IntakeRule
    }
}
