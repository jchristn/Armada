namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada unfreeze</c>.
    /// </summary>
    public class UnfreezeSettings : BaseSettings
    {
        /// <summary>
        /// Freeze ID.
        /// </summary>
        [Description("Freeze ID (frz_...); armada freeze list shows them")]
        [CommandArgument(0, "<freeze>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why it is released")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
