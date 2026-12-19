namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada executive create</c>.
    /// </summary>
    public class ExecutiveCreateSettings : OutputSettings
    {
        /// <summary>
        /// Name of the executive.
        /// </summary>
        [Description("Name of the executive")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Job title.
        /// </summary>
        [Description("Job title")]
        [CommandOption("--title <TITLE>")]
        public string? Title { get; set; }

        /// <summary>
        /// What the executive is for.
        /// </summary>
        [Description("What the executive is for")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// Person it answers to (usr_ prefix, default you).
        /// </summary>
        [Description("Person it answers to (usr_ prefix, default you)")]
        [CommandOption("--owner <ID>")]
        public string? Owner { get; set; }

        /// <summary>
        /// Template to start from, such as VpOfProduct (default: blank).
        /// </summary>
        [Description("Template to start from, such as VpOfProduct (default: blank)")]
        [CommandOption("--template <ID>")]
        public string? Template { get; set; }

        /// <summary>
        /// Start the standing order of the template at once (default: it is kept as a draft).
        /// </summary>
        [Description("Start the standing order of the template at once (default: it is kept as a draft)")]
        [CommandOption("--start-order")]
        public bool StartOrder { get; set; }

        /// <summary>
        /// Starting point: ask-first (default, no authority), dispatch, run-a-team or ship.
        /// </summary>
        [Description("Starting point: ask-first (default, no authority), dispatch, run-a-team or ship")]
        [CommandOption("--start <NAME>")]
        public string? Start { get; set; }

        /// <summary>
        /// Fleet it may work on, by id or name (repeatable).
        /// </summary>
        [Description("Fleet it may work on, by id or name (repeatable)")]
        [CommandOption("--fleet <FLEET>")]
        public string[]? Fleets { get; set; }

        /// <summary>
        /// Vessel it may work on, by id or name (repeatable).
        /// </summary>
        [Description("Vessel it may work on, by id or name (repeatable)")]
        [CommandOption("--vessel <VESSEL>")]
        public string[]? Vessels { get; set; }

        /// <summary>
        /// Let it work on every fleet and vessel.
        /// </summary>
        [Description("Let it work on every fleet and vessel")]
        [CommandOption("--anywhere")]
        public bool Anywhere { get; set; }

        /// <summary>
        /// Captain it may use, by id or name (repeatable, default any).
        /// </summary>
        [Description("Captain it may use, by id or name (repeatable, default any)")]
        [CommandOption("--captain <CAPTAIN>")]
        public string[]? Captains { get; set; }

        /// <summary>
        /// With --start ship: pull-request (default) or merge.
        /// </summary>
        [Description("With --start ship: pull-request (default) or merge")]
        [CommandOption("--ship-by <WAY>")]
        public string? ShipBy { get; set; }

        /// <summary>
        /// With --start run-a-team or ship: most employees below it (default 5).
        /// </summary>
        [Description("With --start run-a-team or ship: most employees below it (default 5)")]
        [CommandOption("--headcount <COUNT>")]
        public int? Headcount { get; set; }

        /// <summary>
        /// Why, kept with the executive.
        /// </summary>
        [Description("Why, kept with the executive")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Show what it could do, and create nothing.
        /// </summary>
        [Description("Show what it could do, and create nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; }
    }
}
