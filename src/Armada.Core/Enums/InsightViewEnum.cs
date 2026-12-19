namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The views of Insights.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InsightViewEnum
    {
        /// <summary>What the work took from people.</summary>
        Attention = 0,
        /// <summary>How each organization does.</summary>
        Organization = 1,
        /// <summary>A scorecard per employee.</summary>
        People = 2,
        /// <summary>Findings and what became of them.</summary>
        Feedback = 3,
        /// <summary>Questions that went up.</summary>
        Escalations = 4,
        /// <summary>Guards that stopped work.</summary>
        Guards = 5,
        /// <summary>Wakes of standing orders.</summary>
        Wakes = 6,
        /// <summary>Tasks to and from other teams.</summary>
        A2a = 7,
        /// <summary>Releases and what followed from them.</summary>
        Publishing = 8,
        /// <summary>Seats, allowance and waiting.</summary>
        Capacity = 9,
        /// <summary>Tokens and their API-equivalent cost.</summary>
        Cost = 10
    }
}
