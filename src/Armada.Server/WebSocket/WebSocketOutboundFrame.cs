namespace Armada.Server.WebSocket
{
    /// <summary>
    /// One frame that waits for a socket.
    /// </summary>
    internal sealed class WebSocketOutboundFrame
    {
        #region Public-Members

        /// <summary>
        /// Serialized frame.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// The record that the frame tells the state of, or null when the frame stands for itself.
        /// </summary>
        public string? RecordKey { get; }

        /// <summary>
        /// When the frame began to wait, as a timestamp of the queue's clock.
        /// </summary>
        public long WaitingSince { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="text">Serialized frame.</param>
        /// <param name="recordKey">Record key, or null.</param>
        /// <param name="waitingSince">When the frame began to wait.</param>
        public WebSocketOutboundFrame(string text, string? recordKey, long waitingSince)
        {
            Text = text;
            RecordKey = recordKey;
            WaitingSince = waitingSince;
        }

        #endregion
    }
}
