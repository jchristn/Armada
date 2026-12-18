namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada secret reveal</c>.
    /// </summary>
    public class SecretRevealSettings : SecretIdSettings
    {
        /// <summary>
        /// Reason.
        /// </summary>
        [Description("Why the value is needed. A person must give one; a personal token scoped to the secret may leave it out")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
