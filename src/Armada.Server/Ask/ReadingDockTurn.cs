namespace Armada.Server.Ask
{
    /// <summary>
    /// Where a turn of a conversation on a vessel reads the vessel (AG-3.13), and what its prompt gains.
    /// </summary>
    public sealed class ReadingDockTurn
    {
        /// <summary>
        /// The reading dock (dck_ prefix), or null when no checkout could be made for this turn.
        /// </summary>
        public string? DockId { get; set; } = null;

        /// <summary>
        /// The checkout's folder on the host that holds it, or null.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;

        /// <summary>
        /// The Harbor that holds the checkout, or null for the Admiral.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// The section added to the turn's prompt: the vessel's context, the chosen playbooks and the dock's rules.
        /// </summary>
        public string PromptSection { get; set; } = "";
    }
}
