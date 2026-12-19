namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the a2a peer add command.
    /// </summary>
    public class PeerAddSettings : OutputSettings
    {
        /// <summary>
        /// Peer name.
        /// </summary>
        [Description("Name of the peer, unique in the tenant")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Description.
        /// </summary>
        [Description("What the peer is")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// Employees it may address.
        /// </summary>
        [Description("An employee it may send tasks to, by ID or name; repeat for more")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string[]? Employees { get; set; }

        /// <summary>
        /// Duties it may ask for.
        /// </summary>
        [Description("A duty it may ask for, such as Judge; repeat for more")]
        [CommandOption("--duty <DUTY>")]
        public string[]? Duties { get; set; }

        /// <summary>
        /// Tasks an hour.
        /// </summary>
        [Description("Most tasks an hour (default 60)")]
        [CommandOption("--per-hour <N>")]
        public int? PerHour { get; set; }

        /// <summary>
        /// Tasks at once.
        /// </summary>
        [Description("Most tasks open at once (default 5)")]
        [CommandOption("--at-once <N>")]
        public int? AtOnce { get; set; }

        /// <summary>
        /// Tasks a day.
        /// </summary>
        [Description("Most tasks a day (default 500)")]
        [CommandOption("--per-day <N>")]
        public int? PerDay { get; set; }
    }
}
