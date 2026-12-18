namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who an escalation or a dispute waits for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EscalationLevelEnum
    {
        /// <summary>A manager below the root of its organization.</summary>
        Manager,

        /// <summary>The executive at the root.</summary>
        Executive,

        /// <summary>A person. A person is never timed out and never answered for.</summary>
        Person
    }
}
