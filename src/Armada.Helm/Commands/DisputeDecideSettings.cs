namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada dispute decide</c>.
    /// </summary>
    public class DisputeDecideSettings : OutputSettings
    {
        /// <summary>
        /// The dispute.
        /// </summary>
        [Description("ID of the disputed finding (fnd_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The decision.
        /// </summary>
        [Description("uphold, overrule, amend-plan or amend-specification")]
        [CommandArgument(1, "<decision>")]
        public string Decision { get; set; } = string.Empty;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why. Both employees read it")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
