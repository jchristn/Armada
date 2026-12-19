namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How the time of a trend is cut.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightBucketEnum
    {
        /// <summary>One point per day.</summary>
        Day = 0,
        /// <summary>One point per week, which begins on Monday.</summary>
        Week = 1,
        /// <summary>One point per calendar month.</summary>
        Month = 2
    }
}
