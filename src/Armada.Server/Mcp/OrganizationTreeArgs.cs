namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of get_organization_tree.
    /// </summary>
    public class OrganizationTreeArgs : PagingArgs
    {
        /// <summary>
        /// Employee at the top (emp_ prefix), or null for a page of every tree.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Whether retired employees are shown.
        /// </summary>
        public bool IncludeRetired { get; set; } = false;
    }
}
