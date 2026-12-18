namespace Armada.Core.Services.Routing
{
    using Armada.Core.Enums;

    /// <summary>
    /// The largest work a size band holds.
    /// </summary>
    public sealed class SizeBandLimit
    {
        /// <summary>
        /// Band.
        /// </summary>
        public SizeBandEnum Band { get; }

        /// <summary>
        /// Most files changed.
        /// </summary>
        public int MaxFiles { get; }

        /// <summary>
        /// Most steps.
        /// </summary>
        public int MaxSteps { get; }

        /// <summary>
        /// Most context, in tokens.
        /// </summary>
        public int MaxContextTokens { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="band">Band.</param>
        /// <param name="maxFiles">Most files.</param>
        /// <param name="maxSteps">Most steps.</param>
        /// <param name="maxContextTokens">Most context tokens.</param>
        public SizeBandLimit(SizeBandEnum band, int maxFiles, int maxSteps, int maxContextTokens)
        {
            Band = band;
            MaxFiles = maxFiles;
            MaxSteps = maxSteps;
            MaxContextTokens = maxContextTokens;
        }
    }
}
