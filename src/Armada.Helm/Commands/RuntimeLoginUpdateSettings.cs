namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login update</c>. Options left out keep their values.
    /// </summary>
    public class RuntimeLoginUpdateSettings : OutputSettings
    {
        /// <summary>
        /// Login ID or name.
        /// </summary>
        [Description("Runtime login ID (rlg_...) or name")]
        [CommandArgument(0, "<login>")]
        public string Login { get; set; } = string.Empty;

        /// <summary>
        /// New name.
        /// </summary>
        [Description("New name")]
        [CommandOption("--name|-n <NAME>")]
        public string? Name { get; set; }

        /// <summary>
        /// New mode (resets the status to Unverified).
        /// </summary>
        [Description("host-default, config-directory or api-key (resets the status to not verified)")]
        [CommandOption("--mode <MODE>")]
        public string? Mode { get; set; }

        /// <summary>
        /// New config directory; an empty value clears it.
        /// </summary>
        [Description("New config directory on the host; \"\" clears it (resets the status to not verified)")]
        [CommandOption("--config-dir <DIR>")]
        public string? ConfigDirectory { get; set; }

        /// <summary>
        /// Concurrency cap; 0 clears it.
        /// </summary>
        [Description("Most missions at once across the login's captains (1-64); 0 clears the cap")]
        [CommandOption("--max-concurrent <N>")]
        public int? MaxConcurrentMissions { get; set; }

        /// <summary>
        /// Notes; an empty value clears them.
        /// </summary>
        [Description("Operator notes; \"\" clears them")]
        [CommandOption("--notes <TEXT>")]
        public string? Notes { get; set; }

        /// <summary>
        /// Whether the login accepts new missions.
        /// </summary>
        [Description("Whether the login accepts new missions (true reactivates a drained login)")]
        [CommandOption("--active <BOOL>")]
        public bool? Active { get; set; }
    }
}
