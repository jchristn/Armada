namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the Admiral decided about a call an agent made.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentActDecisionEnum
    {
        /// <summary>The call was the agent's to make.</summary>
        Allowed,

        /// <summary>The call was not run and waits for an approval.</summary>
        NeedsApproval,

        /// <summary>The call was refused.</summary>
        Refused
    }
}
