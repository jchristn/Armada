namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Ask for a one-time wake: at a time, or after a number of minutes.
    /// </summary>
    public class ScheduleWakeRequest
    {
        /// <summary>
        /// The employee to wake, by id or name. An employee may leave it out, and wakes only itself.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// What to look at or do then.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// When to wake. Give this or <see cref="AfterMinutes"/>. A time without an offset is UTC.
        /// </summary>
        public DateTime? AtUtc { get; set; } = null;

        /// <summary>
        /// Wake after this many minutes. Give this or <see cref="AtUtc"/>.
        /// </summary>
        public int? AfterMinutes { get; set; } = null;
    }
}
