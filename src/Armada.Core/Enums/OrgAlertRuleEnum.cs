namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why an organization raised an alert to its owners (AG-9.11).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OrgAlertRuleEnum
    {
        /// <summary>
        /// An escalation has waited on a person for a day.
        /// </summary>
        EscalationWaiting,

        /// <summary>
        /// The rate at which an employee's work passes the first time fell below its interval of the period before.
        /// </summary>
        FirstPassFell,

        /// <summary>
        /// A manager has as many direct reports as the span guard allows.
        /// </summary>
        SpanLimit,

        /// <summary>
        /// A guard tripped three times on the same employee within a week.
        /// </summary>
        GuardRepeated
    }
}
