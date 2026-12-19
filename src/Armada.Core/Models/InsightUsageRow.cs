namespace Armada.Core.Models
{
    /// <summary>
    /// Token usage of one key in one day, summed by what its price depends on.
    /// </summary>
    internal sealed class InsightUsageRow
    {
        internal RollupRow Key { get; set; } = new RollupRow();

        internal TokenUsageRecord Usage { get; set; } = new TokenUsageRecord();

        internal bool Coordination { get; set; } = false;
    }
}
