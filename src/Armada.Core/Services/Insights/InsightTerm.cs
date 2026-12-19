namespace Armada.Core.Services.Insights
{
    using System;
    using System.Linq;

    /// <summary>
    /// A measure, or some of its parts, that a numerator or a denominator adds up. A part that ends in a colon names every
    /// breakdown that begins with it, and one that begins with a colon every breakdown that ends with it.
    /// </summary>
    internal sealed class InsightTerm
    {
        internal string Measure { get; }

        internal string[] Parts { get; }

        internal InsightTerm(string measure, params string[] parts)
        {
            Measure = measure;
            Parts = parts;
        }

        internal bool Matches(string breakdown)
        {
            return Parts.Length == 0 || Parts.Any(p => p.EndsWith(':') ? breakdown.StartsWith(p, StringComparison.Ordinal) : p.StartsWith(':') ? breakdown.EndsWith(p, StringComparison.Ordinal) : breakdown == p);
        }
    }
}
