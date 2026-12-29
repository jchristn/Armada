namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive folders delete</c>.
    /// </summary>
    public class ExecutiveFolderDeleteSettings : ExecutiveFolderSettings
    {
        /// <summary>
        /// Whether only the folder goes.
        /// </summary>
        [Description("Delete only this folder. Its conversations and subfolders move up one level")]
        [CommandOption("--keep-conversations")]
        public bool KeepConversations { get; set; } = false;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Go ahead without asking first")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
