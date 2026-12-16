namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who may call a route.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RouteAccessEnum
    {
        /// <summary>
        /// Anyone; no CSRF token is needed.
        /// </summary>
        Public,

        /// <summary>
        /// A signed-in Armada user.
        /// </summary>
        User,

        /// <summary>
        /// A signed-in Armada user whose session is not restricted (the tenant is active).
        /// </summary>
        UserUnrestricted,

        /// <summary>
        /// A tenant admin of the account's tenant.
        /// </summary>
        TenantAdmin,

        /// <summary>
        /// A tenant admin whose session is not restricted.
        /// </summary>
        TenantAdminUnrestricted,

        /// <summary>
        /// An onboarding staff account.
        /// </summary>
        Staff
    }
}
