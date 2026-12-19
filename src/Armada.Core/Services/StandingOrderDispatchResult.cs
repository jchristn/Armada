namespace Armada.Core.Services
{
    /// <summary>
    /// What a Dispatch order's wake did: a voyage, or why not.
    /// </summary>
    public sealed class StandingOrderDispatchResult
    {
        /// <summary>
        /// The voyage, or null when it was refused.
        /// </summary>
        public string? VoyageId { get; private set; } = null;

        /// <summary>
        /// Why it was refused.
        /// </summary>
        public string? Reason { get; private set; } = null;

        /// <summary>
        /// Whether a freeze or a guard refused it, which skips the wake rather than failing it.
        /// </summary>
        public bool Held { get; private set; } = false;

        /// <summary>
        /// A voyage was created.
        /// </summary>
        /// <param name="voyageId">The voyage.</param>
        /// <returns>The result.</returns>
        public static StandingOrderDispatchResult Dispatched(string voyageId)
        {
            return new StandingOrderDispatchResult { VoyageId = voyageId };
        }

        /// <summary>
        /// The dispatch was refused.
        /// </summary>
        /// <param name="reason">Why.</param>
        /// <param name="held">Whether a freeze or a guard refused it.</param>
        /// <returns>The result.</returns>
        public static StandingOrderDispatchResult Refused(string reason, bool held = false)
        {
            return new StandingOrderDispatchResult { Reason = reason, Held = held };
        }
    }
}
