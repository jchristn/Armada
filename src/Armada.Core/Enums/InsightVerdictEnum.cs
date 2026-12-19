namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a comparison of two periods shows.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightVerdictEnum
    {
        /// <summary>The intervals overlap.</summary>
        NoMeasurableChange = 0,
        /// <summary>The intervals do not overlap and the later one is better.</summary>
        Better = 1,
        /// <summary>The intervals do not overlap and the later one is worse.</summary>
        Worse = 2,
        /// <summary>One side has fewer than five in its denominator.</summary>
        NotEnoughData = 3,
        /// <summary>The value has no interval, so only the two numbers are given.</summary>
        NotCompared = 4,
        /// <summary>One side has no value.</summary>
        Unavailable = 5
    }
}
