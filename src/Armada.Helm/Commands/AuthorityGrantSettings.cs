namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada authority grant</c>.
    /// </summary>
    public class AuthorityGrantSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Kind of authority.
        /// </summary>
        [Description("Kind of authority, for example Dispatch, Land, OpenPullRequest, Hire, ActForTeam or UseChat (write first in a chat channel)")]
        [CommandArgument(1, "<kind>")]
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Scopes it is narrowed to.
        /// </summary>
        [Description("Where or over what it holds, as Kind=value: Vessel=my-app, Fleet=core, Captain=c1, Pipeline=Reviewed. Vessel=* means everywhere. For UseChat: \"Channel=#builds\", or Channel=acme for every linked channel of the connection acme. Repeat it")]
        [CommandOption("--scope <KIND=VALUE>")]
        public string[]? Scopes { get; set; }

        /// <summary>
        /// Whether the employee may hand it down.
        /// </summary>
        [Description("The employee may hand it down to those below it")]
        [CommandOption("--delegable")]
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// Most pieces of work at once.
        /// </summary>
        [Description("Most pieces of work at once under it")]
        [CommandOption("--parallel <N>")]
        public int? Parallel { get; set; }

        /// <summary>
        /// Most employees under it.
        /// </summary>
        [Description("Most employees it may have below it")]
        [CommandOption("--headcount <N>")]
        public int? Headcount { get; set; }

        /// <summary>
        /// Most levels below it.
        /// </summary>
        [Description("Most levels it may have below it")]
        [CommandOption("--depth <N>")]
        public int? Depth { get; set; }

        /// <summary>
        /// Most retunes per period.
        /// </summary>
        [Description("For Retune: most retunes it may make in its team per period")]
        [CommandOption("--retunes <N>")]
        public int? Retunes { get; set; }

        /// <summary>
        /// The period the retunes are counted over, in hours.
        /// </summary>
        [Description("For Retune: the period --retunes counts over, in hours (default 24)")]
        [CommandOption("--retune-hours <HOURS>")]
        public int? RetuneHours { get; set; }

        /// <summary>
        /// Whether every retune must be tried first.
        /// </summary>
        [Description("For Retune: every retune must be tried on a share of the work first")]
        [CommandOption("--trial-required")]
        public bool TrialRequired { get; set; } = false;

        /// <summary>
        /// Whether a run that has read text from outside may still post without asking (PostOutward).
        /// </summary>
        [Description("PostOutward only: a run that has read text from strangers may still post, with no person reading the post first. Needs named channels and --rate")]
        [CommandOption("--after-untrusted")]
        public bool AfterUntrusted { get; set; } = false;

        /// <summary>
        /// Most posts to one channel in an hour (PostOutward and UseChat).
        /// </summary>
        [Description("PostOutward and UseChat: most posts an hour on each channel")]
        [CommandOption("--rate")]
        public int? Rate { get; set; } = null;

        /// <summary>
        /// Days until it ends.
        /// </summary>
        [Description("Days until it ends (default: it does not)")]
        [CommandOption("--days <DAYS>")]
        public int? Days { get; set; }

        /// <summary>
        /// Why it was granted.
        /// </summary>
        [Description("Why. It is recorded")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Whether to show what the employee could do, and change nothing.
        /// </summary>
        [Description("Say what the employee could do with it, and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;
    }
}
