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
        [Description("Only logins of this harness (claude, codex, gemini, agy, ...)")]
        [CommandOption("--runtime <RUNTIME>")]
        public string? Runtime { get; set; }

        /// <summary>
        /// Only logins on this Harbor.
        /// </summary>
        [Description("Only logins on this Harbor (name or ID)")]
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
        [Description("Only logins with this status: " + RuntimeLoginStatusParser.AcceptedValues)]
        [CommandOption("--status <STATUS>")]
        public string? Status { get; set; }

        /// <summary>
        /// Name contains.
        /// </summary>
        [Description("Only logins whose name contains this text")]
        [CommandOption("--name <TEXT>")]
        public string? Name { get; set; }

        /// <summary>
        /// Row order: name (default), usage, five-hour, weekly, expiry, status or checked.
        /// </summary>
        [Description("Order rows by: name (default); usage (most used limit first, every page), five-hour or weekly (least left first); expiry (soonest first); status; checked (oldest check first). Unknown values sort last")]
        [CommandOption("--sort <ORDER>")]
        public string? Sort { get; set; }
    }
}
