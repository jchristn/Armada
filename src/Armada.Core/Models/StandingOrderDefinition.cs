namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a standing order says, the part a revision records: the objective, what healthy looks like, what the employee may
    /// do about it, where it escalates, its schedule, its action and its catch-up policy.
    /// </summary>
    public class StandingOrderDefinition
    {
        #region Public-Members

        /// <summary>
        /// Short title, shown in lists.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// The objective: what the employee looks after, in its owner's words.
        /// </summary>
        public string Objective { get; set; } = String.Empty;

        /// <summary>
        /// What healthy looks like, so the employee can tell Quiet from Attention.
        /// </summary>
        public string? Healthy { get; set; } = null;

        /// <summary>
        /// What it may do about it without asking. Its authority still decides every act.
        /// </summary>
        public string? MayDo { get; set; } = null;

        /// <summary>
        /// Where it escalates: whom to tell, in words.
        /// </summary>
        public string? EscalateTo { get; set; } = null;

        /// <summary>
        /// How the order says when it is due.
        /// </summary>
        public StandingOrderScheduleEnum Schedule { get; set; } = StandingOrderScheduleEnum.Interval;

        /// <summary>
        /// The shortest interval in minutes, where an interval order starts and where a change brings it back. Never under
        /// the floor of 5 minutes. Null takes wakes.minIntervalMinutes.
        /// </summary>
        public int? MinIntervalMinutes { get; set; } = null;

        /// <summary>
        /// The longest interval in minutes, where backoff stops and where a held order looks again. Never over 7 days. Null
        /// takes wakes.maxIntervalHours.
        /// </summary>
        public int? MaxIntervalMinutes { get; set; } = null;

        /// <summary>
        /// Cron expression (five fields, or six with seconds) of a Cron order.
        /// </summary>
        public string? CronExpression { get; set; } = null;

        /// <summary>
        /// IANA or Windows time zone of the cron expression. Null is UTC.
        /// </summary>
        public string? TimeZone { get; set; } = null;

        /// <summary>
        /// What happens when it is due.
        /// </summary>
        public StandingOrderActionEnum Action { get; set; } = StandingOrderActionEnum.Wake;

        /// <summary>
        /// Vessel of a Dispatch order.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Pipeline (id or name) of a Dispatch order. Null takes the vessel's.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// The employee that does the work of a Dispatch order (emp_ prefix), instead of a pipeline. The order's own employee dispatches it.
        /// </summary>
        public string? WorkEmployeeId { get; set; } = null;

        /// <summary>
        /// The duty of the work of a Dispatch order. With no <see cref="WorkEmployeeId"/>, whoever holds the duty does it.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// What a Dispatch order's mission is told to do. Null uses the objective.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// What it does about due instants it missed.
        /// </summary>
        public WakeCatchUpEnum CatchUp { get; set; } = WakeCatchUpEnum.Skip;

        #endregion

        #region Public-Methods

        /// <summary>
        /// A copy.
        /// </summary>
        /// <returns>The copy.</returns>
        public StandingOrderDefinition Clone()
        {
            return (StandingOrderDefinition)MemberwiseClone();
        }

        #endregion
    }
}
