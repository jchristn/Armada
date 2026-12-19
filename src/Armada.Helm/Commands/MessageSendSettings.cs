namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada message send</c>.
    /// </summary>
    public class MessageSendSettings : OutputSettings
    {
        /// <summary>
        /// The message.
        /// </summary>
        [Description("The message")]
        [CommandArgument(0, "<text>")]
        public string Text { get; set; } = "";

        /// <summary>
        /// Employee to send it to, by ID, name or handle.
        /// </summary>
        [Description("Employee to send it to, by ID, name or handle; repeat for several")]
        [CommandOption("--to <EMPLOYEE>")]
        public string[]? To { get; set; }

        /// <summary>
        /// Thread to answer (mth_...).
        /// </summary>
        [Description("Thread to answer (mth_...); without --to everybody else in it gets the answer")]
        [CommandOption("--thread <ID>")]
        public string? Thread { get; set; }

        /// <summary>
        /// Subject of a new thread (default: the first line of the message).
        /// </summary>
        [Description("Subject of a new thread (default: the first line of the message)")]
        [CommandOption("--subject <TEXT>")]
        public string? Subject { get; set; }

        /// <summary>
        /// Wake the recipients instead of waiting for their next turn.
        /// </summary>
        [Description("Wake the recipients instead of waiting for their next turn")]
        [CommandOption("--urgent")]
        public bool Urgent { get; set; }
    }
}
