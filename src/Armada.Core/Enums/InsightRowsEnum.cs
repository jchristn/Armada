namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How long the rows behind a duration are kept.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum InsightRowsEnum
    {
        // Never deleted by age.
        Kept = 0,
        // As missions and events: dataRetentionDays.
        Work = 1,
        Wakes = 2,
        Findings = 3,
        Messages = 4
    }
}
