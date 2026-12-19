namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada employee-template import.
    /// </summary>
    public class EmployeeTemplateImportSettings : OutputSettings
    {
        /// <summary>
        /// A role file, or a library name.
        /// </summary>
        [Description("A role file (markdown with front matter), or the name of a library role (see: armada employee-template library)")]
        [CommandArgument(0, "<file-or-library-name>")]
        public string Source { get; set; } = "";

        /// <summary>
        /// Name for the template.
        /// </summary>
        [Description("Name for the template, in place of the file's")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; }
    }
}
