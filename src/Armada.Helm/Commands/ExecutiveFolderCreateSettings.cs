namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive folders create</c>.
    /// </summary>
    public class ExecutiveFolderCreateSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Name of the new folder.
        /// </summary>
        [Description("Name of the folder, 1 to 100 characters")]
        [CommandArgument(1, "<folder-name>")]
        public string FolderName { get; set; } = string.Empty;

        /// <summary>
        /// Folder it goes into.
        /// </summary>
        [Description("Folder it goes into, by id or path. Without it the folder is at the top level")]
        [CommandOption("--parent <FOLDER>")]
        public string? Parent { get; set; }
    }
}
