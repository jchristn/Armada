namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// Turns the size probe's counts into a size class and a slice cap (R17-5.1, R17-5.2). Pure and deterministic.
    /// </summary>
    public static class SizeProbeClassifier
    {
        #region Public-Members

        /// <summary>At most this many named files (existing and new) is Small, when the lines also fit.</summary>
        public const int SmallMaxFiles = 2;

        /// <summary>At most this many lines in the named existing files is Small, when the files also fit.</summary>
        public const int SmallMaxLines = 300;

        /// <summary>This many named files or more is Large.</summary>
        public const int LargeMinFiles = 8;

        /// <summary>This many lines in the named existing files or more is Large.</summary>
        public const int LargeMinLines = 1500;

        /// <summary>Completed missions needed before their median diff classes a request that names nothing.</summary>
        public const int MinHistorySamples = 3;

        /// <summary>A median recent diff up to this many changed lines is Small (used only when the request names nothing).</summary>
        public const int HistorySmallMaxLines = 200;

        /// <summary>A median recent diff up to this many changed lines is Medium; above it is Large.</summary>
        public const int HistoryMediumMaxLines = 1000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Class a request. The files and lines it names decide; when it names nothing that resolves, the median diff of
        /// recent completed missions on the vessel decides once there are enough of them, else it is Small.
        /// </summary>
        /// <param name="namedFiles">Existing tracked files the request names.</param>
        /// <param name="newFiles">Paths the request names that do not exist.</param>
        /// <param name="coveredLines">Lines in the named existing files.</param>
        /// <param name="recentDiffLines">Median changed lines of recent completed missions, or null.</param>
        /// <param name="recentDiffSamples">Missions the median was taken over.</param>
        /// <returns>The size class.</returns>
        public static SizeClassEnum Classify(int namedFiles, int newFiles, int coveredLines, int? recentDiffLines, int recentDiffSamples)
        {
            int files = Math.Max(0, namedFiles) + Math.Max(0, newFiles);
            int lines = Math.Max(0, coveredLines);
            if (files == 0)
            {
                if (!recentDiffLines.HasValue || recentDiffSamples < MinHistorySamples) return SizeClassEnum.Small;
                if (recentDiffLines.Value <= HistorySmallMaxLines) return SizeClassEnum.Small;
                return recentDiffLines.Value <= HistoryMediumMaxLines ? SizeClassEnum.Medium : SizeClassEnum.Large;
            }
            if (files >= LargeMinFiles || lines >= LargeMinLines) return SizeClassEnum.Large;
            if (files <= SmallMaxFiles && lines <= SmallMaxLines) return SizeClassEnum.Small;
            return SizeClassEnum.Medium;
        }

        /// <summary>
        /// The server's slice cap for a size class.
        /// </summary>
        /// <param name="sizeClass">Size class.</param>
        /// <param name="settings">Settings.</param>
        /// <returns>The cap (at least 1).</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static int RecommendedCap(SizeClassEnum sizeClass, ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            switch (sizeClass)
            {
                case SizeClassEnum.Large: return settings.ArchitectSliceCapLarge;
                case SizeClassEnum.Medium: return settings.ArchitectSliceCapMedium;
                default: return settings.ArchitectSliceCapSmall;
            }
        }

        /// <summary>
        /// The cap a plan is held to: the pipeline's MaxArchitectSlices when set (0 is unlimited), else the recommendation.
        /// </summary>
        /// <param name="maxArchitectSlices">The voyage's copy of the pipeline's MaxArchitectSlices, or null.</param>
        /// <param name="recommendedCap">The probe's recommendation.</param>
        /// <param name="source">Where the cap came from.</param>
        /// <returns>The cap, or null when unlimited.</returns>
        public static int? ResolveCap(int? maxArchitectSlices, int recommendedCap, out SliceCapSourceEnum source)
        {
            if (!maxArchitectSlices.HasValue)
            {
                source = SliceCapSourceEnum.Probe;
                return Math.Max(1, recommendedCap);
            }
            if (maxArchitectSlices.Value <= 0)
            {
                source = SliceCapSourceEnum.Unlimited;
                return null;
            }
            source = SliceCapSourceEnum.Pipeline;
            return maxArchitectSlices.Value;
        }

        #endregion
    }
}
