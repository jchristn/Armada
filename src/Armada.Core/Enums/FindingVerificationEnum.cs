namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the author of a finding said about the answer.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingVerificationEnum
    {
        /// <summary>
        /// The author agrees with the answer.
        /// </summary>
        Verified,

        /// <summary>
        /// The author does not.
        /// </summary>
        Reopened
    }
}
