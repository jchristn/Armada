namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// What <c>armada notify add</c> and <c>armada notify update</c> write.
    /// </summary>
    public class NotifyWriteSettings : OutputSettings
    {
        /// <summary>
        /// Events.
        /// </summary>
        [Description("An event to send (repeat it), for example proposal.waiting, or * for every event")]
        [CommandOption("--event")]
        public string[]? Events { get; set; } = null;

        /// <summary>
        /// Lowest severity sent.
        /// </summary>
        [Description("Events below this severity are not sent: Info, Warning or Critical")]
        [CommandOption("--min-severity")]
        public string? MinSeverity { get; set; } = null;

        /// <summary>
        /// Cooldown in seconds.
        /// </summary>
        [Description("Seconds within which the same event about the same subject is not sent again (0 to 86400)")]
        [CommandOption("--cooldown")]
        public int? Cooldown { get; set; } = null;

        /// <summary>
        /// Vault secret sent as a bearer token.
        /// </summary>
        [Description("A vault secret (name or sec_ id) sent as a bearer token; \"\" removes it")]
        [CommandOption("--credential")]
        public string? Credential { get; set; } = null;
    }
}
