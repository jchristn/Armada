namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of trigger update: the trigger, what changes, and whether to rotate its secret.
    /// </summary>
    public class TriggerUpdateSettings : TriggerOptionSettings
    {
        /// <summary>
        /// Trigger name or id.
        /// </summary>
        [Description("Trigger name or id (trg_ prefix)")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Turn it on.
        /// </summary>
        [Description("Turn the trigger on")]
        [CommandOption("--enable")]
        public bool Enable { get; set; }

        /// <summary>
        /// Turn it off.
        /// </summary>
        [Description("Turn the trigger off: deliveries are refused with TriggerDisabled")]
        [CommandOption("--disable")]
        public bool Disable { get; set; }

        /// <summary>
        /// Rotate the signing secret.
        /// </summary>
        [Description("Replace the signing secret and print the new one once")]
        [CommandOption("--rotate-secret")]
        public bool RotateSecret { get; set; }
    }
}
