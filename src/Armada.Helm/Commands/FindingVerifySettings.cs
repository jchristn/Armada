namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada finding verify</c>.
    /// </summary>
    public class FindingVerifySettings : FindingIdSettings
    {
        /// <summary>
        /// What was checked.
        /// </summary>
        [Description("What you checked. Required with --reopen")]
        [CommandOption("--evidence <TEXT>")]
        public string? Evidence { get; set; }

        /// <summary>
        /// Object to the answer.
        /// </summary>
        [Description("The answer does not hold: reopen the finding, or dispute a rejection or deferral")]
        [CommandOption("--reopen")]
        public bool Reopen { get; set; }
    }
}
