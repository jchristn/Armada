namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to stopping the running turn of an Ask thread.
    /// </summary>
    public class AskTurnCancelResult
    {
        /// <summary>
        /// Always true: a thread without a running turn answers 409.
        /// </summary>
        public bool Cancelled { get; set; } = false;
    }
}
