namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// Where a release of a vessel runs (AG-8.22).
    /// </summary>
    public sealed class ReleasePlacement
    {
        /// <summary>
        /// The Harbor, or null for the Admiral's own computer.
        /// </summary>
        public string? HarborId { get; init; } = null;

        /// <summary>
        /// Why it cannot run anywhere now, or null.
        /// </summary>
        public string? Problem { get; init; } = null;
    }
}
