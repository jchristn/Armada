namespace Armada.Core.Services.Insights
{
    using Armada.Core.Models;

    /// <summary>
    /// A checked request: what the caller sees, and a reader for the range and for the one before it.
    /// </summary>
    internal sealed class InsightsRequest
    {
        internal InsightScope Scope { get; init; } = new InsightScope();

        internal InsightsReader Now { get; init; } = null!;

        internal InsightsReader Before { get; init; } = null!;
    }
}
