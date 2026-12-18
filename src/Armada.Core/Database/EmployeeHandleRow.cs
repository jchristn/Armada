namespace Armada.Core.Database
{
    /// <summary>
    /// An employee as the handle data step of migration 217 reads it.
    /// </summary>
    internal sealed class EmployeeHandleRow
    {
        internal string Id { get; set; } = "";

        internal string TenantId { get; set; } = "";

        internal string Name { get; set; } = "";

        internal string? Handle { get; set; } = null;
    }
}
