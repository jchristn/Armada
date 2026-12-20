namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A person's standing approval of the proposals for commands on hosts that employees raise (O-26): which exist, turning
    /// one on and revoking it, and which one answers a proposal and in whose name. ProposalDecisions gives the answer, through
    /// the same checks as a person's. Off until a tenant admin turns one on, signed in and elevated, at the Admiral and with an
    /// account nobody outside the tenant just changed (the PersonOnlyActs row StandingApproval). Thread safe.
    /// </summary>
    public sealed class StandingApprovalService
    {
        #region Public-Members

        /// <summary>
        /// Event written when a person turns a standing approval on.
        /// </summary>
        public const string GrantedEvent = "approval.standing.granted";

        /// <summary>
        /// Event written when a standing approval is revoked.
        /// </summary>
        public const string RevokedEvent = "approval.standing.revoked";

        /// <summary>
        /// Event written for each proposal a standing approval approved.
        /// </summary>
        public const string UsedEvent = "approval.standing.used";

        /// <summary>
        /// Longest reason.
        /// </summary>
        public const int MaxReasonLength = 500;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public StandingApprovalService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the caller's tenant's standing approvals, newest first, revoked ones included.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<StandingApproval>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            if (String.IsNullOrEmpty(caller.TenantId)) return EnumerationResult<StandingApproval>.Page(query, new List<StandingApproval>());
            List<StandingApproval> all = await _Database.StandingApprovals.EnumerateAsync(caller.TenantId, token).ConfigureAwait(false);
            return EnumerationResult<StandingApproval>.Page(query, all);
        }

        /// <summary>
        /// Turn a standing approval on. Only a tenant admin or a server admin may, as a signed-in person; the gate in front of
        /// the route also wants a fresh elevation, the Admiral itself and an account nobody outside the tenant just changed.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Scope, employee, kinds of act and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approval, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<StandingApproval>> CreateAsync(AuthContext caller, StandingApprovalRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            if (!CallerKinds.IsPerson(caller) || String.IsNullOrEmpty(caller.TenantId)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only a signed-in person may turn on a standing approval.");
            if (!caller.IsAdmin && !caller.IsTenantAdmin) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only a tenant admin may turn on a standing approval.");
            if (!Enum.IsDefined(request.Scope)) return Refuse(EmployeeWriteStatusEnum.Invalid, "Scope must be one of " + String.Join(", ", Enum.GetNames<StandingApprovalScopeEnum>()) + ".");
            List<HostCommandActKindEnum> acts = (request.Acts ?? new List<HostCommandActKindEnum>()).Distinct().ToList();
            if (acts.Count == 0 || acts.Any(a => !Enum.IsDefined(a))) return Refuse(EmployeeWriteStatusEnum.Invalid, "Acts needs at least one of " + String.Join(", ", Enum.GetNames<HostCommandActKindEnum>()) + ".");
            string? reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            if (reason?.Length > MaxReasonLength) return Refuse(EmployeeWriteStatusEnum.Invalid, "Reason is longer than " + MaxReasonLength + " characters.");

            string? employeeId = String.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId.Trim();
            if (request.Scope == StandingApprovalScopeEnum.Tenant && employeeId != null) return Refuse(EmployeeWriteStatusEnum.Invalid, "A standing approval for the whole tenant names no employee. Leave EmployeeId empty, or choose the scope Team or Employee.");
            if (request.Scope != StandingApprovalScopeEnum.Tenant)
            {
                if (employeeId == null) return Refuse(EmployeeWriteStatusEnum.Invalid, "EmployeeId is required for the scope " + request.Scope + ".");
                Employee? employee = await _Database.Employees.ReadAsync(caller.TenantId, employeeId, token).ConfigureAwait(false);
                if (employee == null) return Refuse(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their ids.");
            }

            StandingApproval approval = new StandingApproval
            {
                TenantId = caller.TenantId,
                Scope = request.Scope,
                EmployeeId = employeeId,
                Acts = acts.OrderBy(a => a).ToList(),
                Reason = reason,
                GrantedByUserId = caller.UserId,
                GrantedByServerAdmin = caller.IsAdmin,
                CreatedUtc = DateTime.UtcNow
            };
            approval = await _Database.StandingApprovals.CreateAsync(approval, token).ConfigureAwait(false);
            await WriteEventAsync(GrantedEvent, "A standing approval of commands on hosts was turned on: " + Describe(approval) + ".", approval, caller.UserId, null, token).ConfigureAwait(false);
            return AuthorityResult<StandingApproval>.Success(approval);
        }

        /// <summary>
        /// Revoke a standing approval. A tenant admin, a server admin, or the person who turned it on may, without an elevation.
        /// Revoking one that is already revoked returns it as it is.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Standing approval id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revoked standing approval, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<AuthorityResult<StandingApproval>> RevokeAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(caller.TenantId) || String.IsNullOrWhiteSpace(id)) return NotFound(id);
            StandingApproval? approval = await _Database.StandingApprovals.ReadAsync(caller.TenantId, id.Trim(), token).ConfigureAwait(false);
            if (approval == null) return NotFound(id);
            bool own = !String.IsNullOrEmpty(caller.UserId) && String.Equals(approval.GrantedByUserId, caller.UserId, StringComparison.Ordinal);
            if (!caller.IsAdmin && !caller.IsTenantAdmin && !own) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only a tenant admin or the person who turned it on may revoke a standing approval.");
            if (approval.Active && await _Database.StandingApprovals.RevokeAsync(approval.TenantId!, approval.Id, caller.UserId, DateTime.UtcNow, token).ConfigureAwait(false))
            {
                approval = (await _Database.StandingApprovals.ReadAsync(approval.TenantId!, approval.Id, token).ConfigureAwait(false))!;
                await WriteEventAsync(RevokedEvent, "A standing approval of commands on hosts was revoked: " + Describe(approval) + ".", approval, caller.UserId, null, token).ConfigureAwait(false);
            }

            return AuthorityResult<StandingApproval>.Success(approval);
        }

        /// <summary>
        /// The standing approvals that are on and reach a proposal's employee for a kind of act, nearest first: the employee's
        /// own, then its team's (its own or a manager's above it), then the tenant's. A proposal that names no employee is reached
        /// by the tenant's only.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">The employee that raised the proposal, or null.</param>
        /// <param name="kind">The kind of act.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approvals that reach it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<List<StandingApproval>> FindReachingAsync(string tenantId, string? employeeId, HostCommandActKindEnum kind, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<StandingApproval> active = (await _Database.StandingApprovals.EnumerateActiveAsync(tenantId, token).ConfigureAwait(false)).Where(a => a.Acts.Contains(kind)).ToList();
            if (active.Count == 0) return active;
            HashSet<string> team = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(employeeId) && active.Any(a => a.Scope == StandingApprovalScopeEnum.Team))
            {
                team.Add(employeeId);
                team.UnionWith((await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false)).Select(e => e.Id));
            }

            List<StandingApproval> reaching = new List<StandingApproval>();
            if (!String.IsNullOrEmpty(employeeId))
            {
                reaching.AddRange(active.Where(a => a.Scope == StandingApprovalScopeEnum.Employee && String.Equals(a.EmployeeId, employeeId, StringComparison.Ordinal)));
                reaching.AddRange(active.Where(a => a.Scope == StandingApprovalScopeEnum.Team && a.EmployeeId != null && team.Contains(a.EmployeeId)));
            }

            reaching.AddRange(active.Where(a => a.Scope == StandingApprovalScopeEnum.Tenant));
            return reaching;
        }

        /// <summary>
        /// The person a standing approval answers as, as a signed-in session whose elevation is the one they gave when they turned
        /// it on, or null when that person may no longer approve such an act: deactivated or gone, or no longer an admin of the
        /// tenant. The caller still applies every check of a person's approval to it.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The person's context, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when approval is null.</exception>
        public async Task<AuthContext?> ReadGrantorAsync(StandingApproval approval, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            if (!approval.Active || String.IsNullOrEmpty(approval.GrantedByUserId) || String.IsNullOrEmpty(approval.TenantId)) return null;
            UserMaster? user = await _Database.Users.ReadByIdAsync(approval.GrantedByUserId, token).ConfigureAwait(false);
            if (user == null || !user.Active) return null;
            bool tenantAdmin = user.IsTenantAdmin && String.Equals(user.TenantId, approval.TenantId, StringComparison.Ordinal);
            if (!user.IsAdmin && !tenantAdmin) return null;
            AuthContext grantor = AuthContext.Authenticated(approval.TenantId, user.Id, user.IsAdmin, tenantAdmin || user.IsAdmin, "StandingApproval", null, user.Email);
            grantor.CredentialKind = CredentialKindEnum.Session;
            grantor.CredentialClient = CredentialClientEnum.Unknown;
            grantor.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(2);
            return grantor;
        }

        /// <summary>
        /// Record that a standing approval approved a proposal: it counts the use, and the event names the person who turned it
        /// on, the standing approval and the proposal.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task RecordUseAsync(StandingApproval approval, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            ArgumentNullException.ThrowIfNull(proposal);
            await _Database.StandingApprovals.MarkUsedAsync(approval.TenantId!, approval.Id, DateTime.UtcNow, token).ConfigureAwait(false);
            await WriteEventAsync(UsedEvent, "Approved at once by the standing approval " + approval.Id + ": " + proposal.Id + " (" + proposal.ToolName + ").", approval, approval.GrantedByUserId, proposal, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The standing approval in a few words.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <returns>The words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when approval is null.</exception>
        public static string Describe(StandingApproval approval)
        {
            ArgumentNullException.ThrowIfNull(approval);
            string scope = approval.Scope == StandingApprovalScopeEnum.Tenant ? "the whole tenant" : (approval.Scope == StandingApprovalScopeEnum.Team ? "the team of " : "the employee ") + approval.EmployeeId;
            return approval.Id + ", " + String.Join(", ", approval.Acts) + " for " + scope;
        }

        #endregion

        #region Private-Methods

        private async Task WriteEventAsync(string type, string message, StandingApproval approval, string? userId, Proposal? proposal, CancellationToken token)
        {
            ArmadaEvent written = new ArmadaEvent(type, message)
            {
                TenantId = approval.TenantId,
                UserId = userId,
                EntityType = proposal == null ? "standing_approval" : "proposal",
                EntityId = proposal?.Id ?? approval.Id,
                MissionId = proposal?.MissionId,
                Payload = JsonSerializer.Serialize(new StandingApprovalEventPayload { StandingApprovalId = approval.Id, GrantedByUserId = approval.GrantedByUserId, ProposalId = proposal?.Id, Tool = proposal?.ToolName })
            };
            await _Database.Events.CreateAsync(written, token).ConfigureAwait(false);
        }

        private static AuthorityResult<StandingApproval> NotFound(string? id)
        {
            return Refuse(EmployeeWriteStatusEnum.NotFound, "Standing approval not found: " + id + ". List the standing approvals to see their ids.");
        }

        private static AuthorityResult<StandingApproval> Refuse(EmployeeWriteStatusEnum status, string message)
        {
            return AuthorityResult<StandingApproval>.Fail(status, message);
        }

        #endregion
    }
}
