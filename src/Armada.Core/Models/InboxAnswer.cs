namespace Armada.Core.Models
{
    /// <summary>
    /// What became of an answer to an inbox item.
    /// </summary>
    public sealed class InboxAnswer
    {
        /// <summary>
        /// Id of the item.
        /// </summary>
        public string ItemId { get; set; } = "";

        /// <summary>
        /// Kind of the item.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// The option that was given.
        /// </summary>
        public string Option { get; set; } = "";

        /// <summary>
        /// What else the person should know, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The answered proposal, or null for another kind.
        /// </summary>
        public Proposal? Proposal { get; set; } = null;
    }
}
