namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A definition and how it is computed: from sums of the rollups, or from the durations of the rows themselves.
    /// </summary>
    internal sealed class InsightMeasure
    {
        internal InsightDefinition Definition { get; }

        internal InsightTerm[] Top { get; init; } = Array.Empty<InsightTerm>();

        internal InsightTerm[] Bottom { get; init; } = Array.Empty<InsightTerm>();

        // When the numerator is zero and this is not, the value is not zero but unknown: tokens with no price cost something.
        internal InsightTerm? Missing { get; init; } = null;

        internal string? MissingReason { get; init; } = null;

        // "per hundred missions" multiplies by a hundred.
        internal double Scale { get; init; } = 1;

        // Given true for SQLite.
        internal Func<bool, DurationSource>? Duration { get; init; } = null;

        internal InsightMeasure(InsightDefinition definition)
        {
            Definition = definition;
        }

        internal IEnumerable<string> Needs()
        {
            return Top.Concat(Bottom).Concat(Missing == null ? Array.Empty<InsightTerm>() : new[] { Missing }).Select(t => t.Measure).Distinct(StringComparer.Ordinal);
        }

        internal bool Supports(InsightDimensionEnum dimension)
        {
            return Definition.Filters.Contains(dimension);
        }
    }
}
