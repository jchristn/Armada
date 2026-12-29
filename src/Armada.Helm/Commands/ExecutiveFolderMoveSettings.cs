namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive folders move</c>.
    /// </summary>
    public class ExecutiveFolderMoveSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Conversations to move.
        /// </summary>
        [Description("One or more conversation ids (ath_ prefix), in the order they get")]
        [CommandArgument(1, "<conversation>")]
        public string[] Conversations { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Folder they go into.
        /// </summary>
        [Description("Folder they go into, by id or path. They go to its top unless --before or --last is given")]
        [CommandOption("--to <FOLDER>")]
        public string? To { get; set; }

        /// <summary>
        /// Whether they leave their folder.
        /// </summary>
        [Description("Take them out of their folder")]
        [CommandOption("--out")]
        public bool Out { get; set; } = false;

        /// <summary>
        /// Conversation they go in front of.
        /// </summary>
        [Description("Put them in front of this conversation of the folder")]
        [CommandOption("--before <CONVERSATION>")]
        public string? Before { get; set; }

        /// <summary>
        /// Whether they go to the end.
        /// </summary>
        [Description("Put them at the end of the folder")]
        [CommandOption("--last")]
        public bool Last { get; set; } = false;
    }
}
