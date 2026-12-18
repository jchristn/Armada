namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to stopping the running turn of a conversation.
    /// </summary>
    public class TurnCancelResult
    {
        /// <summary>
        /// Always true: a thread without a running turn answers 409.
        /// </summary>
        public bool Cancelled { get; set; } = false;
    }
}
