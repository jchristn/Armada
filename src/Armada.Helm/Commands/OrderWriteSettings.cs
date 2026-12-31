namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;

    /// <summary>
    /// Settings for creating or changing a standing order. On update, options left out stay as they are.
    /// </summary>
    public class OrderWriteSettings : OutputSettings
    {
        /// <summary>
        /// Order id, on update.
        /// </summary>
        [Description("Standing order ID (sor_...) to update; leave out to create")]
        [CommandArgument(0, "[order]")]
        public string? Id { get; set; }

        /// <summary>
        /// Employee, on create.
        /// </summary>
        [Description("The employee that follows the order (ID or name); required to create")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Objective.
        /// </summary>
        [Description("What the employee looks after; required to create")]
        [CommandOption("--objective <TEXT>")]
        public string? Objective { get; set; }

        /// <summary>
        /// Title.
        /// </summary>
        [Description("Short title (default: the first line of the objective)")]
        [CommandOption("--title <TEXT>")]
        public string? Title { get; set; }

        /// <summary>
        /// What healthy looks like.
        /// </summary>
        [Description("What healthy looks like")]
        [CommandOption("--healthy <TEXT>")]
        public string? Healthy { get; set; }

        /// <summary>
        /// What it may do without asking.
        /// </summary>
        [Description("What it may do about it without asking")]
        [CommandOption("--may-do <TEXT>")]
        public string? MayDo { get; set; }

        /// <summary>
        /// Where it escalates.
        /// </summary>
        [Description("Where it escalates")]
        [CommandOption("--escalate-to <TEXT>")]
        public string? EscalateTo { get; set; }

        /// <summary>
        /// Shortest interval.
        /// </summary>
        [Description("Shortest interval in minutes (5 or more; default 15)")]
        [CommandOption("--min-minutes <MINUTES>")]
        public int? MinMinutes { get; set; }

        /// <summary>
        /// Longest interval.
        /// </summary>
        [Description("Longest interval in minutes (10080 or less; default 1440)")]
        [CommandOption("--max-minutes <MINUTES>")]
        public int? MaxMinutes { get; set; }

        /// <summary>
        /// Cron expression; makes it a Cron order.
        /// </summary>
        [Description("Cron expression, for example \"0 7 * * 1-5\"; makes the order a Cron order")]
        [CommandOption("--cron <EXPRESSION>")]
        public string? Cron { get; set; }

        /// <summary>
        /// Time zone of the cron expression.
        /// </summary>
        [Description("IANA time zone of the cron expression (default UTC)")]
        [CommandOption("--time-zone <ZONE>")]
        public string? TimeZone { get; set; }

        /// <summary>
        /// Vessel; makes it a Dispatch order.
        /// </summary>
        [Description("Vessel ID; makes the order a Dispatch order whose work runs there")]
        [CommandOption("--vessel <ID>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Pipeline of a Dispatch order.
        /// </summary>
        [Description("Pipeline (ID or name) of a Dispatch order")]
        [CommandOption("--pipeline <PIPELINE>")]
        public string? Pipeline { get; set; }

        /// <summary>
        /// Who does the work, instead of a pipeline.
        /// </summary>
        [Description("The employee that does the dispatched work (name or emp_ id), instead of a pipeline")]
        [CommandOption("--work-employee <EMPLOYEE>")]
        public string? WorkEmployee { get; set; }

        /// <summary>
        /// Duty of the work, instead of a pipeline.
        /// </summary>
        [Description("The duty of the dispatched work, for example Operate, instead of a pipeline")]
        [CommandOption("--work-duty <DUTY>")]
        public DutyEnum? WorkDuty { get; set; }

        /// <summary>
        /// Instructions of a Dispatch order.
        /// </summary>
        [Description("What a Dispatch order's mission is told")]
        [CommandOption("--instructions <TEXT>")]
        public string? Instructions { get; set; }

        /// <summary>
        /// Catch-up policy.
        /// </summary>
        [Description("After a gap: Skip (default) or RunOnce")]
        [CommandOption("--catch-up <POLICY>")]
        public string? CatchUp { get; set; }

        /// <summary>
        /// Create as a draft.
        /// </summary>
        [Description("Create the order as a Draft; resume it to start it")]
        [CommandOption("--draft")]
        public bool Draft { get; set; }

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why, recorded in the revision")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
