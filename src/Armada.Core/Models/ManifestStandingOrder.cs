namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A standing order of an employee in an organization manifest (AG-3.12). An apply matches it to the employee's orders by
    /// its title.
    /// </summary>
    public class ManifestStandingOrder
    {
        /// <summary>
        /// Title, unique among the employee's orders in the file.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// What the employee looks after.
        /// </summary>
        public string? Objective { get; set; } = null;

        /// <summary>
        /// What healthy looks like.
        /// </summary>
        public string? Healthy { get; set; } = null;

        /// <summary>
        /// What it may do without asking.
        /// </summary>
        public string? MayDo { get; set; } = null;

        /// <summary>
        /// Whom it escalates to.
        /// </summary>
        public string? EscalateTo { get; set; } = null;

        /// <summary>
        /// Interval or Cron.
        /// </summary>
        public StandingOrderScheduleEnum? Schedule { get; set; } = null;

        /// <summary>
        /// Shortest interval.
        /// </summary>
        public int? MinIntervalMinutes { get; set; } = null;

        /// <summary>
        /// Longest interval.
        /// </summary>
        public int? MaxIntervalMinutes { get; set; } = null;

        /// <summary>
        /// Cron expression of a Cron order.
        /// </summary>
        public string? CronExpression { get; set; } = null;

        /// <summary>
        /// Time zone of the cron expression.
        /// </summary>
        public string? TimeZone { get; set; } = null;

        /// <summary>
        /// Wake or Dispatch.
        /// </summary>
        public StandingOrderActionEnum? Action { get; set; } = null;

        /// <summary>
        /// Vessel of a Dispatch order, by name.
        /// </summary>
        public string? Vessel { get; set; } = null;

        /// <summary>
        /// Pipeline of a Dispatch order, by name.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// Employee that does the work of a Dispatch order, by name, instead of a pipeline.
        /// </summary>
        public string? WorkEmployee { get; set; } = null;

        /// <summary>
        /// Duty of the work of a Dispatch order.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// Instructions for the turn or the work.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// What happens to wakes that were missed.
        /// </summary>
        public WakeCatchUpEnum? CatchUp { get; set; } = null;

        /// <summary>
        /// Draft or Active, for an order the apply creates. An order that exists keeps its state.
        /// </summary>
        public StandingOrderStateEnum? State { get; set; } = null;
    }
}
