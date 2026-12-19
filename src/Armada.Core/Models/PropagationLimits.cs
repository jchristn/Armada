namespace Armada.Core.Models
{
    /// <summary>
    /// Sizes of a propagation and of a release's record (AG-8.16, AG-8.21).
    /// </summary>
    public static class PropagationLimits
    {
        /// <summary>
        /// Most repositories in one propagation.
        /// </summary>
        public const int MaxTargets = 500;

        /// <summary>
        /// Most acts in the record of one release.
        /// </summary>
        public const int MaxAuditActs = 2000;

        /// <summary>
        /// Batch width while the fan-out guard is turned off.
        /// </summary>
        public const int DefaultBatchWidth = 8;
    }
}
