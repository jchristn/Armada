namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The answer of the slice disjointness check (R17-5.11).
    /// </summary>
    public sealed class SliceDisjointnessResult
    {
        #region Public-Members

        /// <summary>Why the slices may not run together, or None.</summary>
        public SliceOverlapKindEnum Kind { get; set; } = SliceOverlapKindEnum.None;

        /// <summary>True when the slices may run concurrently.</summary>
        public bool Disjoint => Kind == SliceOverlapKindEnum.None;

        /// <summary>The paths that collide, for example "tally/orders.py and tally/*.py"; null when none.</summary>
        public string? Detail { get; set; } = null;

        #endregion
    }
}
