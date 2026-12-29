namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for commands about one conversation folder of an executive.
    /// </summary>
    public class ExecutiveFolderSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Folder, by id or path.
        /// </summary>
        [Description("Folder id (cfl_ prefix) or path, such as \"Release 2.1/Docs\"")]
        [CommandArgument(1, "<folder>")]
        public string Folder { get; set; } = string.Empty;
    }
}
