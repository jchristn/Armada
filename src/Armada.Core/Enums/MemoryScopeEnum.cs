namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who a memory belongs to and who reads it (AG-5.1). A tenant memory is the 1.x kind: tenant-wide or one person's, and
    /// optionally about one vessel. The other three belong to an employee, named by the memory's employee id.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MemoryScopeEnum
    {
        /// <summary>
        /// A tenant memory, tenant-wide or one person's, as in 1.x. Visibility follows the memory's Scope.
        /// </summary>
        Tenant,

        /// <summary>
        /// An employee's own notes. The employee reads and writes them; its managers read them.
        /// </summary>
        Employee,

        /// <summary>
        /// A manager's notes for its team. The manager writes them and everyone below it reads them.
        /// </summary>
        Team,

        /// <summary>
        /// The root executive's notes for its organization. Only the root writes them and everyone under it reads them.
        /// </summary>
        Organization
    }
}
