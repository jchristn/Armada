namespace Armada.Tui.Widgets
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Chart rendering style.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChartKindEnum
    {
        /// <summary>
        /// Braille line chart.
        /// </summary>
        Line = 0,

        /// <summary>
        /// Horizontal bar chart (one bar per label).
        /// </summary>
        Bar = 1,

        /// <summary>
        /// One-row sparkline.
        /// </summary>
        Sparkline = 2,

        /// <summary>
        /// One row per label on a scale from nothing to everything: the rate as a dot in the interval it lies in. The three
        /// series are the rate, the lower end and the upper end, from 0 to 1.
        /// </summary>
        Interval = 3
    }
}
