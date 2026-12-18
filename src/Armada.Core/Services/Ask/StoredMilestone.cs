namespace Armada.Core.Services.Ask
{
    /// <summary>
    /// A milestone that was reached and is still to be posted, as the tracked work's row holds it.
    /// </summary>
    public class StoredMilestone
    {
        /// <summary>
        /// Id of the message it becomes, chosen when it was reached, so it is posted once.
        /// </summary>
        public string MessageId { get; set; } = string.Empty;

        /// <summary>
        /// The milestone.
        /// </summary>
        public AskMilestone Milestone { get; set; } = new AskMilestone();
    }
}
