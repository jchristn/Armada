namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login adopt</c>.
    /// </summary>
    public class RuntimeLoginAdoptSettings : OutputSettings
    {
        /// <summary>
        /// Name for the adopted login.
        /// </summary>
        [Description("Name for the adopted login")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Harness.
        /// </summary>
        [Description("Harness: claude (default), codex, gemini, agy, cursor, opencode, pi, mux")]
        [CommandOption("--runtime|-r <RUNTIME>")]
        public string? Runtime { get; set; }

        /// <summary>
        /// Harbor that hosts the login.
        /// </summary>
        [Description("Harbor ID that hosts the login (default: the Admiral host)")]
        [CommandOption("--harbor <HARBOR>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Mode of the discovered login.
        /// </summary>
        [Description("host-default (default) or config-directory, as discover reported it")]
        [CommandOption("--mode <MODE>")]
        public string? Mode { get; set; }

        /// <summary>
        /// Directory discover reported.
        /// </summary>
        [Description("Config directory discover reported (used in place, never moved)")]
        [CommandOption("--config-dir <DIR>")]
        public string? ConfigDirectory { get; set; }
    }
}
