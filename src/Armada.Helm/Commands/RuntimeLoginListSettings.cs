namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login list</c>.
    /// </summary>
    public class RuntimeLoginListSettings : BaseSettings
    {
        /// <summary>
        /// Only logins of this runtime.
        /// </summary>
        [Description("Only logins of this runtime (claude, codex, gemini, agy, ...)")]
        [CommandOption("--runtime <RUNTIME>")]
        public string? Runtime { get; set; }

        /// <summary>
        /// Only logins on this Harbor.
        /// </summary>
        [Description("Only logins on this Harbor (ID)")]
        [CommandOption("--harbor <HARBOR>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Only logins on the Admiral host.
        /// </summary>
        [Description("Only logins on the Admiral host")]
        [CommandOption("--admiral-host")]
        public bool AdmiralHost { get; set; } = false;

        /// <summary>
        /// Only logins with this status.
        /// </summary>
        [Description("Only logins with this status: Unverified, SignedIn, SignedOut, Expired, Unreachable, Error")]
        [CommandOption("--status <STATUS>")]
        public string? Status { get; set; }

        /// <summary>
        /// Name contains.
        /// </summary>
        [Description("Only logins whose name contains this text")]
        [CommandOption("--name <TEXT>")]
        public string? Name { get; set; }
    }
}
