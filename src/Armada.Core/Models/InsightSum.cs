namespace Armada.Core.Models
{
    /// <summary>
    /// A sum over rollup rows.
    /// </summary>
    internal sealed class InsightSum
    {
        // The day, when the sums are by day, else empty.
        internal string Day { get; set; } = "";

        // The dimension it is grouped by, else empty.
        internal string Key { get; set; } = "";

        internal string Measure { get; set; } = "";

        internal string Breakdown { get; set; } = "";

        internal long Amount { get; set; } = 0;

        internal bool Estimated { get; set; } = false;
    }
}
