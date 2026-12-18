namespace Armada.Core.Models
{
    /// <summary>
    /// The estimate of a slice and the result of its fit check, as routing reads them.
    /// </summary>
    public sealed class SliceFitFacts
    {
        /// <summary>
        /// Fit check result (Fits, TooLarge, NoCandidate or Unknown), or null when the slice was not checked.
        /// </summary>
        public string? FitResult { get; set; } = null;

        /// <summary>
        /// Files the slice is estimated to change.
        /// </summary>
        public int? Files { get; set; } = null;

        /// <summary>
        /// Steps the slice is estimated to take.
        /// </summary>
        public int? Steps { get; set; } = null;

        /// <summary>
        /// Context the slice is estimated to need, in tokens.
        /// </summary>
        public int? ContextTokens { get; set; } = null;
    }
}
