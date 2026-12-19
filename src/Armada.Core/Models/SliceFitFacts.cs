namespace Armada.Core.Models
{
    using Armada.Core.Enums;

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

        /// <summary>
        /// Tier the slice was given, or null.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Captain target the slice was given, or null.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Who chose the employee, captain and tier of the slice, or null when that is not known.
        /// </summary>
        public SliceChoiceSourceEnum? ChosenBy { get; set; } = null;
    }
}
