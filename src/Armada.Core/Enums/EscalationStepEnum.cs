namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One thing that happened to an escalation.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EscalationStepEnum
    {
        /// <summary>An employee raised it.</summary>
        Raised,

        /// <summary>The same question was raised again after an answer, and went back to the one who answered.</summary>
        RaisedAgain,

        /// <summary>It was raised again after two answers, and went one level above the last one.</summary>
        SkippedLevel,

        /// <summary>The manager that held it passed it up.</summary>
        PassedUp,

        /// <summary>The manager that held it did not answer within the service time.</summary>
        TimedOut,

        /// <summary>It was answered.</summary>
        Answered,

        /// <summary>The work that raised it ended.</summary>
        Cancelled
    }
}
