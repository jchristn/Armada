namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// When an employee wakes by itself next, and why. With no <see cref="DueUtc"/> and no <see cref="Triggers"/>, nothing
    /// will ever wake it: it works only when somebody asks.
    /// </summary>
    public class NextWake
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// When it wakes next, or null when no time is set.
        /// </summary>
        public DateTime? DueUtc { get; set; } = null;

        /// <summary>
        /// Why: Schedule for a standing order, or Once for a wake asked for this one time. Null without a time.
        /// </summary>
        public WakeSourceEnum? Source { get; set; } = null;

        /// <summary>
        /// The standing order that is due next, or null.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// The title of that order. Null for a one-time wake, whose note may be private.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// The one-time wake that is due next, or null.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// Whether a freeze holds the employee, so that nothing wakes it until the freeze ends.
        /// </summary>
        public bool Frozen { get; set; } = false;

        /// <summary>
        /// Triggers that wake it when something happens.
        /// </summary>
        public int Triggers { get; set; } = 0;

        /// <summary>
        /// How many chat channels it listens to: a message there wakes it.
        /// </summary>
        public int Channels { get; set; } = 0;

        /// <summary>
        /// Standing orders that are still drafts and wake nobody until a person starts them.
        /// </summary>
        public int Drafts { get; set; } = 0;

        /// <summary>
        /// Standing orders that are paused.
        /// </summary>
        public int Paused { get; set; } = 0;
    }
}
