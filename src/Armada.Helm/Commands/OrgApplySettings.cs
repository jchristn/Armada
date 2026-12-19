namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada org apply</c>.
    /// </summary>
    public class OrgApplySettings : OutputSettings
    {
        /// <summary>
        /// Manifest file, or - for standard input.
        /// </summary>
        [Description("Manifest file (YAML), or - to read standard input")]
        [CommandArgument(0, "<file>")]
        public string File { get; set; } = "";

        /// <summary>
        /// Print what would change and change nothing.
        /// </summary>
        [Description("Print what would be created, changed, moved and retired, and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Why; recorded on the apply and on every revision it writes.
        /// </summary>
        [Description("Why; recorded on the apply and on every revision it writes")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Grant the authority the manifest asks for.
        /// </summary>
        [Description("Grant the authority the manifest asks for (asks you to confirm your sign-in); without it the asks go on the checklist")]
        [CommandOption("--grant-authority")]
        public bool GrantAuthority { get; set; } = false;

        /// <summary>
        /// Apply only these employees of the manifest.
        /// </summary>
        [Description("Apply only this employee of the manifest; repeat for more")]
        [CommandOption("--only <NAME>")]
        public string[]? Only { get; set; }
    }
}
