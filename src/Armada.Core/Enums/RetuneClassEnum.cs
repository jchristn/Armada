namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A class of change a retune makes to an employee's definition. An authority item of kind Retune names the classes it covers.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetuneClassEnum
    {
        /// <summary>
        /// The instructions: the prompt template, or text written for the employee.
        /// </summary>
        Instructions,

        /// <summary>
        /// The skills attached to the employee.
        /// </summary>
        Skills,

        /// <summary>
        /// The tools the employee may call.
        /// </summary>
        Tools,

        /// <summary>
        /// Captain priorities, the ladder, the default captain, the selection strategy and the time limits.
        /// </summary>
        Routing,

        /// <summary>
        /// The duties the employee is qualified for.
        /// </summary>
        Duties,

        /// <summary>
        /// The employee's standing orders (from Phase 5).
        /// </summary>
        StandingOrder,

        /// <summary>
        /// How often and on what the employee wakes (from Phase 5).
        /// </summary>
        WakeTuning,

        /// <summary>
        /// The envelope of work the employee takes (from Phase 6).
        /// </summary>
        Envelope
    }
}
