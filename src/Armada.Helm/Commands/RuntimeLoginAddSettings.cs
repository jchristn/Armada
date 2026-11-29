namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login add</c>.
    /// </summary>
    public class RuntimeLoginAddSettings : OutputSettings
    {
        /// <summary>
        /// Login name.
        /// </summary>
        [Description("Name of the login, unique per host and runtime (for example personal or work)")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Harness the login is for.
        /// </summary>
        [Description("Harness: claude (default), codex, gemini, agy, cursor, opencode, pi, mux")]
        [CommandOption("--runtime|-r <RUNTIME>")]
        public string? Runtime { get; set; }

        /// <summary>
        /// Harbor that hosts the login; omit for the Admiral host.
        /// </summary>
        [Description("Harbor ID that hosts the login (default: the Admiral host)")]
        [CommandOption("--harbor <HARBOR>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Login mode.
        /// </summary>
        [Description("host-default, config-directory (default) or api-key")]
        [CommandOption("--mode <MODE>")]
        public string? Mode { get; set; }

        /// <summary>
        /// CLI config directory on the host.
        /// </summary>
        [Description("CLI config directory on the host, in the host's form (default: a managed directory under the host's RuntimeLogins.ManagedRoot, ~/.armada/logins unless that setting or ARMADA_DATA_DIR moves it)")]
        [CommandOption("--config-dir <DIR>")]
        public string? ConfigDirectory { get; set; }

        /// <summary>
        /// Read an API key from standard input (implies --mode api-key).
        /// </summary>
        [Description("Read an API key from standard input (implies --mode api-key); never pass a key as an argument")]
        [CommandOption("--api-key-stdin")]
        public bool ApiKeyStdin { get; set; } = false;

        /// <summary>
        /// Most missions at once across every captain on the login.
        /// </summary>
        [Description("Most missions at once across every captain on the login (1-64; default unlimited)")]
        [CommandOption("--max-concurrent <N>")]
        public int? MaxConcurrentMissions { get; set; }

        /// <summary>
        /// Operator notes.
        /// </summary>
        [Description("Operator notes")]
        [CommandOption("--notes <TEXT>")]
        public string? Notes { get; set; }

        /// <summary>
        /// Verify right after creating, without waiting for Enter.
        /// </summary>
        [Description("Verify right after creating instead of waiting for Enter")]
        [CommandOption("--verify")]
        public bool Verify { get; set; } = false;

        /// <summary>
        /// Do not offer to verify.
        /// </summary>
        [Description("Do not offer to verify after creating")]
        [CommandOption("--no-verify")]
        public bool NoVerify { get; set; } = false;
    }
}
