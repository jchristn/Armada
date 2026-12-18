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
        /// Whether to wait for the answer and print it.
        /// </summary>
        [Description("Wait until the executive has answered, and print what it says")]
        [CommandOption("--follow")]
        public bool Follow { get; set; } = false;
    }
}
