namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who a portal session belongs to.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SessionKindEnum
    {
        /// <summary>
        /// An Armada user.
        /// </summary>
        User,

        /// <summary>
        /// An onboarding staff account.
        /// </summary>
        Staff
    }
}
