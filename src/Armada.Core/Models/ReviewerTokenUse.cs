namespace Armada.Core.Models
{
    /// <summary>
    /// What earlier reviews of seeded changes used on one captain and model, to estimate what the next ones will use.
    /// </summary>
    public class ReviewerTokenUse
    {
        /// <summary>
        /// Reviews whose use is known.
        /// </summary>
        public long Reviews { get; set; } = 0;

        /// <summary>
        /// Tokens they used together, input and output.
        /// </summary>
        public long Tokens { get; set; } = 0;

        /// <summary>
        /// Roughly what a number of reviews will use.
        /// </summary>
        /// <param name="reviews">Reviews to come.</param>
        /// <returns>Tokens, or null when no earlier review says.</returns>
        public long? Estimate(int reviews)
        {
            if (Reviews <= 0 || Tokens <= 0 || reviews <= 0) return null;
            return (long)((double)Tokens / Reviews * reviews);
        }
    }
}
