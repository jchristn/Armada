namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Executives' offices: who may talk to an executive, who reads the conversations shared in its office, and who hears
    /// what would go to its owner. An executive with no owner, as the built-in one is after an upgrade, is open to everyone
    /// in the tenant, and its notices go to the tenant admins. Thread safe.
    /// </summary>
    public class OfficeService
    {
        /// <summary>
        /// Most people an event about a shared conversation is sent to.
        /// </summary>
        public const int MaxReaders = 200;

        /// <summary>
        /// Most managers walked up from an employee to find its office.
        /// </summary>
        public const int MaxChain = 64;

        /// <summary>
        /// Called with the executive's id after its owner or members changed, or null.
        /// </summary>
        public Action<string>? OnOfficeChanged { get; set; } = null;

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public OfficeService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The tenant's built-in executive.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive, or null when the tenant has none yet.</returns>
        public async Task<Employee?> ReadBuiltInAsync(string? tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) return null;
            List<Employee> executives = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { IsBuiltIn = true, HasOffice = true }, token).ConfigureAwait(false);
            return executives.OrderBy(e => e.CreatedUtc).FirstOrDefault();
        }

        /// <summary>
        /// Read an executive the caller may see: one the caller may talk to, or any of the tenant for an admin.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive, or null when it does not exist, has no office or is hidden from the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<Employee?> ReadAsync(AuthContext caller, string? employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(employeeId)) return null;
            Employee? executive = await _Database.Employees.ReadAsync(employeeId.Trim(), token).ConfigureAwait(false);
            if (executive == null || !executive.HasOffice) return null;
            return IsAdminOf(caller, executive) || await CanConverseAsync(caller, executive, token).ConfigureAwait(false) ? executive : null;
        }

        /// <summary>
        /// Read an employee the caller may open a conversation with (AG-3.13): an executive the caller may talk to, or any
        /// other active employee of the caller's tenant that the caller can see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null when it does not exist or is hidden from the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<Employee?> ReadConversableAsync(AuthContext caller, string? employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(employeeId)) return null;
            Employee? employee = await _Database.Employees.ReadAsync(employeeId.Trim(), token).ConfigureAwait(false);
            if (employee == null) return null;
            if (employee.HasOffice) return IsAdminOf(caller, employee) || await CanConverseAsync(caller, employee, token).ConfigureAwait(false) ? employee : null;
            if (!String.Equals(caller.TenantId, employee.TenantId, StringComparison.Ordinal)) return null;
            return ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId) ? employee : null;
        }

        /// <summary>
        /// The office a conversation with the employee belongs to: the employee's own when it has one, else the nearest
        /// executive above it, whose desk shows the conversation (AG-3.13).
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive, or null when there is none.</returns>
        public async Task<Employee?> OfficeOfAsync(string? employeeId, CancellationToken token = default)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            string? at = employeeId;
            while (!String.IsNullOrEmpty(at) && seen.Add(at) && seen.Count <= MaxChain)
            {
                Employee? employee = await _Database.Employees.ReadAsync(at, token).ConfigureAwait(false);
                if (employee == null) return null;
                if (employee.HasOffice) return employee;
                at = employee.ParentEmployeeId;
            }

            return null;
        }

        /// <summary>
        /// Whether the caller may talk to the executive.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="executive">Executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for its owner, its members and the tenant's admins, and for everyone in the tenant when it has no owner.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> CanConverseAsync(AuthContext caller, Employee executive, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(executive);
            if (!executive.HasOffice || !String.Equals(caller.TenantId, executive.TenantId, StringComparison.Ordinal)) return false;
            if (executive.OwnerUserId == null || IsAdminOf(caller, executive) || IsOwner(caller, executive)) return true;
            return !String.IsNullOrEmpty(caller.UserId) && await _Database.OfficeMembers.ReadAsync(executive.TenantId!, executive.Id, caller.UserId, token).ConfigureAwait(false) != null;
        }

        /// <summary>
        /// The people who read a conversation beside the one who started it: the owner and the members of the office while it is
        /// shared, and nobody otherwise.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User ids, without the one who started it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the conversation is null.</exception>
        public async Task<List<string>> ReadersAsync(Conversation conversation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            if (!conversation.Shared || String.IsNullOrEmpty(conversation.EmployeeId) || String.IsNullOrEmpty(conversation.TenantId)) return new List<string>();
            Employee? executive = await OfficeOfAsync(conversation.EmployeeId, token).ConfigureAwait(false);
            if (executive == null) return new List<string>();
            List<string> readers = await _Database.OfficeMembers.EnumerateUserIdsAsync(conversation.TenantId, executive.Id, MaxReaders, token).ConfigureAwait(false);
            if (executive.OwnerUserId != null) readers.Add(executive.OwnerUserId);
            return readers.Where(r => !String.Equals(r, conversation.UserId, StringComparison.Ordinal)).Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Whether the person reads a shared conversation as the owner or a member of its office.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the person may read it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the conversation is null.</exception>
        public async Task<bool> CanReadSharedAsync(string? userId, Conversation conversation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            if (!conversation.Shared || String.IsNullOrEmpty(userId) || String.IsNullOrEmpty(conversation.EmployeeId) || String.IsNullOrEmpty(conversation.TenantId)) return false;
            Employee? executive = await OfficeOfAsync(conversation.EmployeeId, token).ConfigureAwait(false);
            if (executive == null) return false;
            if (await _Database.OfficeMembers.ReadAsync(conversation.TenantId, executive.Id, userId, token).ConfigureAwait(false) != null) return true;
            return String.Equals(executive.OwnerUserId, userId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Who hears what would go to the executive's owner: the owner, or the tenant's active admins while it has none.
        /// </summary>
        /// <param name="executive">Executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User ids.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the executive is null.</exception>
        public async Task<List<string>> NoticeRecipientsAsync(Employee executive, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(executive);
            if (executive.OwnerUserId != null) return new List<string> { executive.OwnerUserId };
            List<UserMaster> users = await _Database.Users.EnumerateAsync(executive.TenantId!, token).ConfigureAwait(false);
            return users.Where(u => u.Active && (u.IsTenantAdmin || u.IsAdmin)).Select(u => u.Id).ToList();
        }

        /// <summary>
        /// One page of the members of an office.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the caller may not see the executive.</exception>
        public async Task<EnumerationResult<OfficeMember>> EnumerateMembersAsync(AuthContext caller, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            Employee executive = await RequireAsync(caller, employeeId, token).ConfigureAwait(false);
            return await _Database.OfficeMembers.EnumerateAsync(executive.TenantId!, executive.Id, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Add a person to the office, or change whether the person may approve.
        /// </summary>
        /// <param name="caller">The executive's owner, or an admin of the tenant.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="userId">Person.</param>
        /// <param name="canApprove">Whether the person may approve.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The member.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the caller may not see the executive.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change its members.</exception>
        /// <exception cref="ArgumentException">Thrown when the person is not in the tenant.</exception>
        public async Task<OfficeMember> SetMemberAsync(AuthContext caller, string employeeId, string userId, bool canApprove, CancellationToken token = default)
        {
            Employee executive = await RequireManagedAsync(caller, employeeId, token).ConfigureAwait(false);
            UserMaster? user = String.IsNullOrWhiteSpace(userId) ? null : await _Database.Users.ReadAsync(executive.TenantId!, userId.Trim(), token).ConfigureAwait(false);
            if (user == null) throw new ArgumentException("User '" + userId + "' was not found in this tenant.");
            await _Database.OfficeMembers.SetAsync(new OfficeMember { TenantId = executive.TenantId!, EmployeeId = executive.Id, UserId = user.Id, CanApprove = canApprove, AddedByUserId = caller.UserId }, token).ConfigureAwait(false);
            OnOfficeChanged?.Invoke(executive.Id);
            return (await _Database.OfficeMembers.ReadAsync(executive.TenantId!, executive.Id, user.Id, token).ConfigureAwait(false))!;
        }

        /// <summary>
        /// Take a person out of the office. The person's own conversations stay, and take no more messages while the executive
        /// has an owner.
        /// </summary>
        /// <param name="caller">The executive's owner, or an admin of the tenant.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="userId">Person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the person was no member.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the caller may not see the executive.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change its members.</exception>
        public async Task<bool> RemoveMemberAsync(AuthContext caller, string employeeId, string userId, CancellationToken token = default)
        {
            Employee executive = await RequireManagedAsync(caller, employeeId, token).ConfigureAwait(false);
            bool removed = !String.IsNullOrWhiteSpace(userId) && await _Database.OfficeMembers.DeleteAsync(executive.TenantId!, executive.Id, userId.Trim(), token).ConfigureAwait(false);
            if (removed) OnOfficeChanged?.Invoke(executive.Id);
            return removed;
        }

        private async Task<Employee> RequireAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            return await ReadAsync(caller, employeeId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Executive not found: " + employeeId + ". List the executives to see their ids.");
        }

        private async Task<Employee> RequireManagedAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            Employee executive = await RequireAsync(caller, employeeId, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(caller.MissionId) || !String.IsNullOrEmpty(caller.ConversationId)) throw new UnauthorizedAccessException("An agent may not change who is in an office.");
            if (!IsAdminOf(caller, executive) && !IsOwner(caller, executive)) throw new UnauthorizedAccessException("Only the executive's owner or a tenant admin may change who is in its office.");
            if (executive.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(executive.Name + " is retired.");
            return executive;
        }

        private static bool IsAdminOf(AuthContext caller, Employee executive)
        {
            return caller.IsAdmin || (caller.IsTenantAdmin && String.Equals(caller.TenantId, executive.TenantId, StringComparison.Ordinal));
        }

        private static bool IsOwner(AuthContext caller, Employee executive)
        {
            return !String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, executive.OwnerUserId, StringComparison.Ordinal);
        }
    }
}
