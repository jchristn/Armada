namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Hours in which no push reaches a person, in their own time zone. Only the first tier (Decision) can break them, and only
    /// when the person allows it.
    /// </summary>
    public class QuietHours
    {
        /// <summary>
        /// IANA time zone, for example Europe/Berlin.
        /// </summary>
        public string TimeZone { get; set; } = "UTC";

        /// <summary>
        /// Start, local time HH:mm.
        /// </summary>
        public string Start { get; set; } = "22:00";

        /// <summary>
        /// End, local time HH:mm. An end before the start runs past midnight.
        /// </summary>
        public string End { get; set; } = "07:00";

        /// <summary>
        /// Whether a Decision item (work waits for an answer) is pushed during quiet hours.
        /// </summary>
        public bool FirstTierBreaks { get; set; } = false;
    }
}
