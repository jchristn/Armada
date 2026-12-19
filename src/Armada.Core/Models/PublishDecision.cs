namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What the probe of a registry means for one publish intent (AG-8.13).
    /// </summary>
    public class PublishDecision
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settlement">What to do.</param>
        /// <param name="reason">Why, for a person.</param>
        public PublishDecision(PublishSettlementEnum settlement, string reason)
        {
            Settlement = settlement;
            Reason = reason;
        }

        /// <summary>
        /// What to do.
        /// </summary>
        public PublishSettlementEnum Settlement { get; }

        /// <summary>
        /// Why, for a person.
        /// </summary>
        public string Reason { get; }
    }
}
