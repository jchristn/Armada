namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an Architect's slice cap came from (R17-5.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SliceCapSourceEnum
    {
        /// <summary>
        /// The size probe's recommendation for its size class (the server's per-class default).
        /// </summary>
        [EnumMember(Value = "Probe")]
        Probe,

        /// <summary>
        /// The pipeline's MaxArchitectSlices.
        /// </summary>
        [EnumMember(Value = "Pipeline")]
        Pipeline,

        /// <summary>
        /// No cap: the pipeline's MaxArchitectSlices is 0, the 1.6.0 behavior.
        /// </summary>
        [EnumMember(Value = "Unlimited")]
        Unlimited
    }
}
