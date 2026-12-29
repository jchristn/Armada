namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive conversations</c>.
    /// </summary>
    public class ExecutiveConversationsSettings : EmployeeRecordsSettings
    {
        /// <summary>
        /// Text the title must hold.
        /// </summary>
        [Description("Text the title must hold")]
        [CommandOption("--search <TEXT>")]
        public string? Search { get; set; }

        /// <summary>
        /// Whether archived conversations are listed too.
        /// </summary>
        [Description("List archived conversations too")]
        [CommandOption("--archived")]
        public bool Archived { get; set; } = false;

        /// <summary>
        /// Whether to list what others shared with the office instead of the caller's own.
        /// </summary>
        [Description("List the conversations others shared with the office")]
        [CommandOption("--shared")]
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Folder whose conversations are listed.
        /// </summary>
        [Description("List only the conversations directly in this folder, by id or path, in their order")]
        [CommandOption("--folder <FOLDER>")]
        public string? Folder { get; set; }

        /// <summary>
        /// Whether to list only conversations outside folders.
        /// </summary>
        [Description("List only the conversations that are in no folder")]
        [CommandOption("--unfiled")]
        public bool Unfiled { get; set; } = false;
    }
}
