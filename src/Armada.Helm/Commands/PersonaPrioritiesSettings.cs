namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada persona priorities</c>.
    /// </summary>
    public class PersonaPrioritiesSettings : PersonaNameSettings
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
        /// Persona selection strategy, or server to return to the server setting.
        /// </summary>
        [Description("Selection strategy for this persona: lowest-usage, first-available, drain, fastest, or server (use the server setting)")]
        [CommandOption("--strategy <STRATEGY>")]
        public string? Strategy { get; set; }
    }
}
