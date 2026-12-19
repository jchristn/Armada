namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a guard limit is set.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardLimitScopeEnum
    {
        /// <summary>
        /// In settings.json, for everyone.
        /// </summary>
        Server,

        /// <summary>
        /// For the tenant.
        /// </summary>
        Tenant,

        /// <summary>
        /// For an executive and everyone below it. Stricter only.
        /// </summary>
        Subtree,

        /// <summary>
        /// For one lineage, by the person who released its freeze.
        /// </summary>
        Lineage
    }
}
