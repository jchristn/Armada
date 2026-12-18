namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the trial list command.
    /// </summary>
    public class TrialListSettings : BaseSettings
    {
        /// <summary>
        /// Only the trials of this employee (name or ID)
        /// </summary>
        [Description("Only the trials of this employee (emp_ id)")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Also list trials that ended
        /// </summary>
        [Description("Also list trials that ended")]
        [CommandOption("--all")]
        public bool All { get; set; }
    }
}
