namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive folders update</c>.
    /// </summary>
    public class ExecutiveFolderUpdateSettings : ExecutiveFolderSettings
    {
        /// <summary>
        /// New name.
        /// </summary>
        [Description("New name, 1 to 100 characters")]
        [CommandOption("--name <TEXT>")]
        public string? NewName { get; set; }

        /// <summary>
        /// Folder it moves into.
        /// </summary>
        [Description("Move it into this folder, by id or path, with everything in it")]
        [CommandOption("--parent <FOLDER>")]
        public string? Parent { get; set; }

        /// <summary>
        /// Whether it moves to the top level.
        /// </summary>
        [Description("Move it to the top level")]
        [CommandOption("--top")]
        public bool Top { get; set; } = false;

        /// <summary>
        /// Folder it goes in front of.
        /// </summary>
        [Description("Put it in front of this folder, by id or path. Without --parent or --top it moves to where that folder is")]
        [CommandOption("--before <FOLDER>")]
        public string? Before { get; set; }

        /// <summary>
        /// Whether it goes behind the other folders.
        /// </summary>
        [Description("Put it behind the other folders of its level")]
        [CommandOption("--last")]
        public bool Last { get; set; } = false;

        /// <summary>
        /// Whether to close it.
        /// </summary>
        [Description("Show it closed in every client")]
        [CommandOption("--collapse")]
        public bool Collapse { get; set; } = false;

        /// <summary>
        /// Whether to open it.
        /// </summary>
        [Description("Show it open in every client")]
        [CommandOption("--expand")]
        public bool Expand { get; set; } = false;
    }
}
