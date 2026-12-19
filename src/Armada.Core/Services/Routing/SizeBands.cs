namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The limits of each size band (AG-6.5). A piece of work is in the smallest band whose every limit is at least its known
    /// measures; a measure that is not known is not compared.
    /// </summary>
    public static class SizeBands
    {
        private static readonly IReadOnlyList<SizeBandLimit> _Limits = new List<SizeBandLimit>
        {
            new SizeBandLimit(SizeBandEnum.Tiny, 1, 3, 8000),
            new SizeBandLimit(SizeBandEnum.Small, 3, 8, 32000),
            new SizeBandLimit(SizeBandEnum.Medium, 8, 20, 64000),
            new SizeBandLimit(SizeBandEnum.Large, 20, 50, 128000)
        }.AsReadOnly();

        /// <summary>
        /// The limits of the bands below Huge, smallest first. Huge has no limit.
        /// </summary>
        public static IReadOnlyList<SizeBandLimit> Limits => _Limits;

        /// <summary>
        /// The band of a piece of work.
        /// </summary>
        /// <param name="files">Files it changes, or null when not known.</param>
        /// <param name="steps">Steps it takes, or null when not known.</param>
        /// <param name="contextTokens">Context it needs in tokens, or null when not known.</param>
        /// <returns>The band, or null when no measure is known.</returns>
        public static SizeBandEnum? Of(int? files, int? steps, int? contextTokens)
        {
            if (!files.HasValue && !steps.HasValue && !contextTokens.HasValue) return null;
            foreach (SizeBandLimit limit in _Limits)
            {
                if (files.HasValue && files.Value > limit.MaxFiles) continue;
                if (steps.HasValue && steps.Value > limit.MaxSteps) continue;
                if (contextTokens.HasValue && contextTokens.Value > limit.MaxContextTokens) continue;
                return limit.Band;
            }

            return SizeBandEnum.Huge;
        }

        /// <summary>
        /// Parse a stored band.
        /// </summary>
        /// <param name="value">Stored text.</param>
        /// <returns>The band, or null.</returns>
        public static SizeBandEnum? Parse(object? value)
        {
            if (value == null || value is DBNull) return null;
            string? text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            return Enum.TryParse(text, true, out SizeBandEnum band) && Enum.IsDefined(band) ? band : null;
        }
    }
}
