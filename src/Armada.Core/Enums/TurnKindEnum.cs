namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a turn runs.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TurnKindEnum
    {
        /// <summary>A person sent a message.</summary>
        Message,

        /// <summary>A proposal the employee made was approved, and it continues the conversation.</summary>
        FollowUp,

        /// <summary>The conversation is summarized.</summary>
        Summary,

        /// <summary>Work the conversation started has finished, and the employee reports the result.</summary>
        Report,

        /// <summary>A milestone update is worded.</summary>
        Narration,

        /// <summary>Another employee asked a question, and this one answers it read-only. The turn has no conversation.</summary>
        Consult
    }
}
