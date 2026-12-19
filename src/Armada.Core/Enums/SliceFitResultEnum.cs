namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the fit check (AG-6.3) found for one slice of a plan.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SliceFitResultEnum
    {
        /// <summary>
        /// The estimate is within the effective limit and at least one captain can take the slice.
        /// </summary>
        [EnumMember(Value = "Fits")]
        Fits,

        /// <summary>
        /// The estimate is over the effective limit: more files, steps or context than the employee, the vessel or the
        /// mission allows. The slice is split or given to another employee before any captain starts.
        /// </summary>
        [EnumMember(Value = "TooLarge")]
        TooLarge,

        /// <summary>
        /// No captain the slice may run on serves what it needs (its context or capabilities), or none matches its target.
        /// </summary>
        [EnumMember(Value = "NoCandidate")]
        NoCandidate,

        /// <summary>
        /// The slice has no estimate, or nothing limits it. Allowed, and flagged.
        /// </summary>
        [EnumMember(Value = "Unknown")]
        Unknown
    }
}
