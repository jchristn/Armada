namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada freeze list</c>.
    /// </summary>
    public class FreezeListSettings : BaseSettings
    {
        /// <summary>
        /// Also list released freezes.
        /// </summary>
        [Description("Also list released freezes")]
        [CommandOption("--all")]
        public bool All { get; set; } = false;
    }
}
