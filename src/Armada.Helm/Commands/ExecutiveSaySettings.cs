namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive say</c>.
    /// </summary>
    public class ExecutiveSaySettings : EmployeeNameSettings
    {
        /// <summary>
        /// What to say.
        /// </summary>
        [Description("The message")]
        [CommandArgument(1, "<message>")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Conversation to go on with.
        /// </summary>
        [Description("Go on with this conversation (ath_ prefix). Without it a new one starts")]
        [CommandOption("--conversation <ID>")]
        public string? Conversation { get; set; }

        /// <summary>
        /// Whether the new conversation is shared, so that the employee may keep notes of what is said in it.
        /// </summary>
        [Description("Share the new conversation with the owner and the members of the office. Only then may the employee keep notes of what you say, for its later wakes")]
        [CommandOption("--shared")]
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Folder the new conversation goes into.
        /// </summary>
        [Description("Put the new conversation into this folder, by id or path")]
        [CommandOption("--folder <FOLDER>")]
        public string? Folder { get; set; }

        /// <summary>
        /// Whether to wait for the answer and print it.
        /// </summary>
        [Description("Wait until the executive has answered, and print what it says")]
        [CommandOption("--follow")]
        public bool Follow { get; set; } = false;
    }
}
