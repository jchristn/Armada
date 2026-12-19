namespace Armada.Tui.Screens.Insights
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a table of Insights is drawn.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightFormEnum
    {
        /// <summary>
        /// The table alone.
        /// </summary>
        None = 0,

        /// <summary>
        /// Columns over time, one sign per part, with an optional line.
        /// </summary>
        Stack = 1,

        /// <summary>
        /// Columns of one value over time, with a line of another one.
        /// </summary>
        Trend = 2,

        /// <summary>
        /// A bar in each row of the table.
        /// </summary>
        Bars = 3,

        /// <summary>
        /// A rate in its interval in each row of the table.
        /// </summary>
        Intervals = 4,

        /// <summary>
        /// Weekday by hour.
        /// </summary>
        Heatmap = 5
    }
}
