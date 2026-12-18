namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP arguments for set_employee_cli_permission_policy.
    /// </summary>
    public class EmployeeCliPermissionPolicyArgs
    {
        /// <summary>
        /// Employee ID (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Refuse, ApproveInArmada, or Bypass; omit or null to clear (inherit).
        /// </summary>
        public string? Policy { get; set; } = null;
    }
}
