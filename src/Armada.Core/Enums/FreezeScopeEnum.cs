namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a freeze holds.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FreezeScopeEnum
    {
        /// <summary>
        /// One employee.
        /// </summary>
        Employee,

        /// <summary>
        /// An employee and everyone below it.
        /// </summary>
        Subtree,

        /// <summary>
        /// Everything under the root of a lineage.
        /// </summary>
        Lineage,

        /// <summary>
        /// Everything in the tenant.
        /// </summary>
        Tenant,

        /// <summary>
        /// Everything on the Admiral.
        /// </summary>
        Server
    }
}
