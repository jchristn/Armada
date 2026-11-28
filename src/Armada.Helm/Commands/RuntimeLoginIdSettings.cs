namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the runtime login commands that act on one login (show, verify, sign-in, set-key, drain).
    /// </summary>
    public class RuntimeLoginIdSettings : OutputSettings
    {
        /// <summary>
        /// Login ID or name.
        /// </summary>
        [Description("Runtime login ID (rlg_...) or name")]
        [CommandArgument(0, "<login>")]
        public string Login { get; set; } = string.Empty;
    }
}
