namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of trigger test: the trigger and a sample payload.
    /// </summary>
    public class TriggerTestSettings : TriggerIdSettings
    {
        /// <summary>
        /// File holding the sample.
        /// </summary>
        [Description("File holding the sample body, as a sender would post it")]
        [CommandOption("--payload-file <PATH>")]
        public string? PayloadFile { get; set; }

        /// <summary>
        /// Event name.
        /// </summary>
        [Description("The X-GitHub-Event of a GitHub sample, or the event type of an Event sample")]
        [CommandOption("--event <NAME>")]
        public string? EventName { get; set; }

        /// <summary>
        /// Fire it.
        /// </summary>
        [Description("Fire the sample, skipping the signature, rate and replay checks")]
        [CommandOption("--fire")]
        public bool Fire { get; set; }
    }
}
