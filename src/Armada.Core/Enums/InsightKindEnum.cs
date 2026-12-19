namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an Insights value is computed, which says how its interval is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightKindEnum
    {
        /// <summary>Numerator out of denominator, with a 95% Wilson interval.</summary>
        Proportion = 0,
        /// <summary>A count over another count, with a 95% Poisson interval of the numerator.</summary>
        Ratio = 1,
        /// <summary>A part of a sum, such as tokens. It has no interval, because its parts are not independent.</summary>
        Share = 2,
        /// <summary>A sum over a count. It has no interval.</summary>
        Mean = 3,
        /// <summary>A total.</summary>
        Count = 4,
        /// <summary>A median, with the 90th percentile in P90.</summary>
        Median = 5
    }
}
