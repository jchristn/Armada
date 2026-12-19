namespace Armada.Core.Services.Insights
{
    /// <summary>
    /// Rows that say how long something took. Read from the rows themselves, because a median cannot be added up from days.
    /// </summary>
    internal sealed class DurationSource
    {
        // Table, time, filters and where. Its amount is not used.
        internal RollupSource Rows { get; }

        // Milliseconds of one row.
        internal string Milliseconds { get; }

        // What the percentiles can be split by, or null.
        internal string? Split { get; init; } = null;

        // Days the rows are kept. Null keeps them.
        internal Armada.Core.Enums.InsightRowsEnum Kept { get; init; } = Armada.Core.Enums.InsightRowsEnum.Kept;

        internal DurationSource(RollupSource rows, string milliseconds)
        {
            Rows = rows;
            Milliseconds = milliseconds;
        }
    }
}
