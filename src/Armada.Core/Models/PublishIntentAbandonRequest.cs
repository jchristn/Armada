namespace Armada.Core.Models
{
    /// <summary>
    /// Give up a publish intent (AG-8.13).
    /// </summary>
    public class PublishIntentAbandonRequest
    {
        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
