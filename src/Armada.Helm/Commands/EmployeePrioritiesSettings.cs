namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada employee priorities</c>.
    /// </summary>
    public class EmployeePrioritiesSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Captain priority specs in order.
        /// </summary>
        [Description("Captain priority as key=value pairs: captain=, login= (ID or name), runtime=, model=, endpoint=, tier=; repeat in order")]
        [CommandOption("--priority <SPEC>")]
        public string[]? Priorities { get; set; }

        /// <summary>
        /// Remove every priority.
        /// </summary>
        [Description("Remove every priority (routing then uses the default captain order)")]
        [CommandOption("--clear")]
        public bool Clear { get; set; }

        /// <summary>
        /// Employee selection strategy, or server to return to the server setting.
        /// </summary>
        [Description("Selection strategy for this employee: lowest-usage, first-available, drain, fastest, or server (use the server setting)")]
        [CommandOption("--strategy <STRATEGY>")]
        public string? Strategy { get; set; }
    }
}
