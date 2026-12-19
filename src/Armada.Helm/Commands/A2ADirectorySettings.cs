namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada a2a directory</c>.
    /// </summary>
    public class A2ADirectorySettings : A2AUrlSettings
    {
        /// <summary>
        /// Agents to return.
        /// </summary>
        [Description("Agents to return, 1 to 1000 (default: 50)")]
        [CommandOption("--max-results <COUNT>")]
        public int? MaxResults { get; set; }

        /// <summary>
        /// Position of the next agents.
        /// </summary>
        [Description("Token printed by the last call, to read the agents that follow")]
        [CommandOption("--continuation-token <TOKEN>")]
        public string? ContinuationToken { get; set; }

        /// <summary>
        /// Refuse a page size out of range.
        /// </summary>
        /// <returns>The validation result.</returns>
        public override ValidationResult Validate()
        {
            if (MaxResults < 1 || MaxResults > 1000) return ValidationResult.Error("--max-results must be 1 to 1000.");
            return base.Validate();
        }
    }
}
