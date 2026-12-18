namespace Armada.Core.Database
{
    /// <summary>
    /// Who decides a command prompt raised inside the organization of an executive, as SQL both providers run: the person
    /// who owns the executive. The one place that says so; the members of an office who may approve join here.
    /// </summary>
    internal static class CliPermissionApproverSql
    {
        /// <summary>
        /// Every column of a request and <c>approver_user_id</c>.
        /// </summary>
        internal const string Select = "SELECT cli_permission_requests.*, (SELECT e.owner_user_id FROM employees e WHERE e.id = cli_permission_requests.executive_id) AS approver_user_id FROM cli_permission_requests";

        /// <summary>
        /// The requests <c>@user_id</c> may see without being an admin: their own, and those of their executives.
        /// </summary>
        internal const string VisibleToUser = "(user_id = @user_id OR executive_id IN (SELECT e.id FROM employees e WHERE e.owner_user_id = @user_id))";
    }
}
