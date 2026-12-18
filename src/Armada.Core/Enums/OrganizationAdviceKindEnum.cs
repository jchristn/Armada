namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a piece of organization advice points out.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OrganizationAdviceKindEnum
    {
        /// <summary>
        /// An employee that had no work in the last thirty days.
        /// </summary>
        Idle,

        /// <summary>
        /// A manager with as many direct reports as it may have.
        /// </summary>
        AtSpanLimit,

        /// <summary>
        /// Two employees whose definitions have the same content.
        /// </summary>
        DuplicateDefinition,

        /// <summary>
        /// An employee that no captain may serve.
        /// </summary>
        NoCaptain,

        /// <summary>
        /// An Agent Card that fails the lint.
        /// </summary>
        CardLint
    }
}
