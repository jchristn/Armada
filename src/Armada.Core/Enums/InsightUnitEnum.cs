namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an Insights value counts.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightUnitEnum
    {
        /// <summary>Things.</summary>
        Count = 0,
        /// <summary>A part of a whole, from 0 to 1.</summary>
        Rate = 1,
        /// <summary>One count over another. It can exceed 1.</summary>
        Ratio = 2,
        /// <summary>Time.</summary>
        Milliseconds = 3,
        /// <summary>Tokens.</summary>
        Tokens = 4,
        /// <summary>US dollars.</summary>
        Usd = 5
    }
}
