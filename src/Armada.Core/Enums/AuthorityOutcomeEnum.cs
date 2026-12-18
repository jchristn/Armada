namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What AuthorityService answers about an act.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityOutcomeEnum
    {
        /// <summary>The act runs.</summary>
        Allowed,

        /// <summary>The act waits for one of the approvers the answer names.</summary>
        NeedsApproval,

        /// <summary>Nobody can approve the act for this caller.</summary>
        Refused
    }
}
