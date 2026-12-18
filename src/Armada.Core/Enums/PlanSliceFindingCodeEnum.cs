namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the plan validator found wrong with a slice's v5 fields (AG-6.2) or its fit (AG-6.3).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PlanSliceFindingCodeEnum
    {
        /// <summary>
        /// A field of contract v5 in a plan of an earlier version.
        /// </summary>
        [EnumMember(Value = "NeedsContractV5")]
        NeedsContractV5,

        /// <summary>
        /// The duty is not one Armada knows.
        /// </summary>
        [EnumMember(Value = "UnknownDuty")]
        UnknownDuty,

        /// <summary>
        /// The tier is not Economy, Standard or Premium.
        /// </summary>
        [EnumMember(Value = "InvalidTier")]
        InvalidTier,

        /// <summary>
        /// The estimate holds a count below one or above the largest allowed.
        /// </summary>
        [EnumMember(Value = "InvalidEstimate")]
        InvalidEstimate,

        /// <summary>
        /// The captain target names no captain, login or runtime, or a kind and a value that do not match.
        /// </summary>
        [EnumMember(Value = "InvalidCaptainTarget")]
        InvalidCaptainTarget,

        /// <summary>
        /// The employee is not one the plan's tenant has.
        /// </summary>
        [EnumMember(Value = "UnknownEmployee")]
        UnknownEmployee,

        /// <summary>
        /// The employee does not hold the slice's duty.
        /// </summary>
        [EnumMember(Value = "EmployeeLacksDuty")]
        EmployeeLacksDuty,

        /// <summary>
        /// The captain target is outside the dispatching executive's ChooseCaptain scope.
        /// </summary>
        [EnumMember(Value = "CaptainOutOfScope")]
        CaptainOutOfScope,

        /// <summary>
        /// The verifier is not an employee the plan's tenant has.
        /// </summary>
        [EnumMember(Value = "UnknownVerifier")]
        UnknownVerifier,

        /// <summary>
        /// The verifier is the employee that builds the slice.
        /// </summary>
        [EnumMember(Value = "VerifierIsBuilder")]
        VerifierIsBuilder,

        /// <summary>
        /// The slice's estimate is over its effective limit.
        /// </summary>
        [EnumMember(Value = "TooLarge")]
        TooLarge,

        /// <summary>
        /// No captain the slice may run on can take it.
        /// </summary>
        [EnumMember(Value = "NoCandidate")]
        NoCandidate
    }
}
