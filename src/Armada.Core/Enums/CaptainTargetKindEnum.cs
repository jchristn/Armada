namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a captain target asks for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CaptainTargetKindEnum
    {
        /// <summary>One specific captain.</summary>
        Captain,
        /// <summary>Any captain bound to one runtime login.</summary>
        Login,
        /// <summary>Any captain of one runtime, optionally one model.</summary>
        Runtime
    }
}
