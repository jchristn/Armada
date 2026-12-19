namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How much an escalation matters to the one who raised it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EscalationSeverityEnum
    {
        /// <summary>Worth an answer when there is time.</summary>
        Normal,

        /// <summary>It holds back something that matters.</summary>
        High,

        /// <summary>Something is going wrong until it is answered.</summary>
        Critical
    }
}
