namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a budget counts.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BudgetScopeEnum
    {
        /// <summary>
        /// The work of one employee.
        /// </summary>
        Employee,

        /// <summary>
        /// The work of one employee and everybody below it.
        /// </summary>
        Subtree,

        /// <summary>
        /// Everything under the root of one lineage.
        /// </summary>
        Lineage,

        /// <summary>
        /// All work of the tenant.
        /// </summary>
        Tenant
    }
}
