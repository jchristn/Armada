namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada unfreeze</c>.
    /// </summary>
    public class UnfreezeSettings : OutputSettings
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

        /// <summary>
        /// A higher limit for a lineage that a guard froze.
        /// </summary>
        [Description("For a lineage a guard froze: let this lineage alone go on up to this limit")]
        [CommandOption("--limit <LIMIT>")]
        public long? Limit { get; set; }

        /// <summary>
        /// Close the lineage that a guard froze.
        /// </summary>
        [Description("For a lineage a guard froze: cancel what is left of it and close it")]
        [CommandOption("--close")]
        public bool Close { get; set; }
    }
}
