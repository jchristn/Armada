namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for commands that list the records of one trigger.
    /// </summary>
    public class TriggerRecordsSettings : BaseSettings
    {
        /// <summary>
        /// Trigger name or id.
        /// </summary>
        [Description("Trigger name or id (trg_ prefix)")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";
    }
}
