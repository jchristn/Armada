namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive list</c>.
    /// </summary>
    public class ExecutiveListSettings : BaseSettings
    {
        /// <summary>
        /// Whether retired executives are listed too.
        /// </summary>
        [Description("List retired executives too")]
        [CommandOption("--all")]
        public bool All { get; set; } = false;
    }
}
