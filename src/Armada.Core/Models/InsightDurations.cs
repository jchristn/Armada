namespace Armada.Core.Models
{
    /// <summary>
    /// How long something took, over the rows of a range: exact nearest-rank percentiles.
    /// </summary>
    internal sealed class InsightDurations
    {
        internal string Key { get; set; } = "";

        internal long Count { get; set; } = 0;

        internal long MedianMs { get; set; } = 0;

        internal long P90Ms { get; set; } = 0;
    }
}
