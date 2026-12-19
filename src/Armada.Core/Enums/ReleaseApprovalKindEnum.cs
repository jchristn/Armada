namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a person is asked to approve about a release (AG-8.11, AG-8.15).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseApprovalKindEnum
    {
        /// <summary>
        /// The version of a release, before anything is built or published.
        /// </summary>
        Version,

        /// <summary>
        /// Withdrawing a published version.
        /// </summary>
        Withdrawal
    }
}
