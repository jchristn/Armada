namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the vessel scaffold command.
    /// </summary>
    public class VesselScaffoldSettings : OutputSettings
    {
        /// <summary>
        /// Repository, as account/name.
        /// </summary>
        [Description("The new repository, as account/name")]
        [CommandArgument(0, "<account/name>")]
        public string Repository { get; set; } = string.Empty;

        /// <summary>
        /// Fleet name or identifier.
        /// </summary>
        [Description("Fleet name or ID the vessel joins")]
        [CommandOption("--fleet|-f <FLEET>")]
        public string? Fleet { get; set; }

        /// <summary>
        /// Who can see the repository.
        /// </summary>
        [Description("Private (default), Internal or Public")]
        [CommandOption("--visibility <VISIBILITY>")]
        public string? Visibility { get; set; }

        /// <summary>
        /// Template to start from.
        /// </summary>
        [Description("Template the Admiral offers; omit to start from nothing")]
        [CommandOption("--template|-t <TEMPLATE>")]
        public string? Template { get; set; }

        /// <summary>
        /// One line about the repository.
        /// </summary>
        [Description("One line about the repository")]
        [CommandOption("--description|-d <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// File with what a mission writes first.
        /// </summary>
        [Description("File with what a mission writes before the first commit")]
        [CommandOption("--instructions-file <FILE>")]
        public string? InstructionsFile { get; set; }

        /// <summary>
        /// Default branch.
        /// </summary>
        [Description("Default branch name (default main)")]
        [CommandOption("--branch|-b <BRANCH>")]
        public string? Branch { get; set; }

        /// <summary>
        /// Only print what would happen.
        /// </summary>
        [Description("Print what would happen without creating anything")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; }
    }
}
