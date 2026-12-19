namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// What a Publish stage's gate says about one tool call (AG-8.12).
    /// </summary>
    public sealed class PublishToolDecision
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="allowed">Whether it may run.</param>
        /// <param name="message">Why not, for the captain.</param>
        public PublishToolDecision(bool allowed, string message)
        {
            Allowed = allowed;
            Message = message;
        }

        /// <summary>
        /// Whether it may run.
        /// </summary>
        public bool Allowed { get; }

        /// <summary>
        /// Why not, for the captain. Empty when it may.
        /// </summary>
        public string Message { get; }
    }
}
