namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a standing order says when it is due.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StandingOrderScheduleEnum
    {
        /// <summary>
        /// An interval that backs off while the employee finds nothing to do, between the order's minimum and maximum.
        /// </summary>
        Interval,

        /// <summary>
        /// A cron expression in a time zone. Backoff does not apply.
        /// </summary>
        Cron
    }
}
