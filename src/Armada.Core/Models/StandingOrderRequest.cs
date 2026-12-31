namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A new standing order, or a change of one. On a change, a field left out stays as it is.
    /// </summary>
    public class StandingOrderRequest
    {
        /// <summary>
        /// The employee that follows it, by id or name. Required to create; it cannot change.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Short title. Defaults to the first line of the objective.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the employee looks after. Required to create.
        /// </summary>
        public string? Objective { get; set; } = null;

        /// <summary>
        /// What healthy looks like.
        /// </summary>
        public string? Healthy { get; set; } = null;

        /// <summary>
        /// What it may do about it without asking.
        /// </summary>
        public string? MayDo { get; set; } = null;

        /// <summary>
        /// Where it escalates.
        /// </summary>
        public string? EscalateTo { get; set; } = null;

        /// <summary>
        /// Interval (default) or Cron.
        /// </summary>
        public StandingOrderScheduleEnum? Schedule { get; set; } = null;

        /// <summary>
        /// Shortest interval in minutes: 5 or more. Default wakes.minIntervalMinutes (15).
        /// </summary>
        public int? MinIntervalMinutes { get; set; } = null;

        /// <summary>
        /// Longest interval in minutes: 7 days or less. Default wakes.maxIntervalHours (24 hours).
        /// </summary>
        public int? MaxIntervalMinutes { get; set; } = null;

        /// <summary>
        /// Cron expression of a Cron order.
        /// </summary>
        public string? CronExpression { get; set; } = null;

        /// <summary>
        /// Time zone of the cron expression. Default UTC.
        /// </summary>
        public string? TimeZone { get; set; } = null;

        /// <summary>
        /// Wake (default) or Dispatch.
        /// </summary>
        public StandingOrderActionEnum? Action { get; set; } = null;

        /// <summary>
        /// Vessel of a Dispatch order.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Pipeline of a Dispatch order, by id or name.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// The employee that does the work of a Dispatch order, by id or name, instead of a pipeline. Naming a pipeline clears it, and
        /// naming it clears the pipeline. An empty string clears it.
        /// </summary>
        public string? WorkEmployee { get; set; } = null;

        /// <summary>
        /// The duty of the work of a Dispatch order. Alone, whoever holds the duty does it. With WorkEmployee, that employee must have
        /// it. Naming a WorkEmployee without a duty clears it.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// What a Dispatch order's mission is told.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Skip (default) or RunOnce.
        /// </summary>
        public WakeCatchUpEnum? CatchUp { get; set; } = null;

        /// <summary>
        /// Draft or Active, on create only. Default Active.
        /// </summary>
        public StandingOrderStateEnum? State { get; set; } = null;

        /// <summary>
        /// Why, recorded in the revision.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
