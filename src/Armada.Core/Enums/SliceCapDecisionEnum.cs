namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What Armada does with an Architect plan measured against its slice cap (R17-5.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SliceCapDecisionEnum
    {
        /// <summary>
        /// The plan fits the cap, or no cap applies.
        /// </summary>
        [EnumMember(Value = "Within")]
        Within,

        /// <summary>
        /// The plan is over the cap for the first time: send it back once through output repair with the reason.
        /// </summary>
        [EnumMember(Value = "Bounce")]
        Bounce,

        /// <summary>
        /// The plan is over the cap again (or cannot be sent back): accept it and warn.
        /// </summary>
        [EnumMember(Value = "AcceptOverCap")]
        AcceptOverCap
    }
}
