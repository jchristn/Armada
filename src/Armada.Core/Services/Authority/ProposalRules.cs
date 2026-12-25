namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who may answer a proposal, what an approval is based on and whether that has moved, and the authority that would make the
    /// next one unnecessary (AG-2.14, AG-2.21). The approver set is the executive's owner, the approvers of its office, the
    /// tenant's administrators, and the people whose request raised the proposal. Each may only approve an act their own role
    /// covers. Holds no state, so it is thread safe.
    /// </summary>
    public sealed class ProposalRules
    {
        #region Private-Members

        private const int _MaxListed = 20;
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ProposalRules(DatabaseDriver database, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a proposal is this caller's to look at and deny. A run never is, whatever it carries.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for the executive's owner, an approver of its office, an administrator of the tenant and the people whose request raised it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> MayDenyAsync(AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(proposal);
            if (!IsAnswerer(caller) || !String.Equals(caller.TenantId, proposal.TenantId, StringComparison.Ordinal)) return false;
            if (String.Equals(caller.UserId, proposal.UserId, StringComparison.Ordinal)) return true;
            string? executiveId = proposal.ExecutiveId ?? proposal.EmployeeId;

            // A person's own action waits for that person and nobody else.
            if (executiveId == null) return false;
            if (caller.IsAdmin || caller.IsTenantAdmin) return true;
            if ((await AskersAsync(proposal, token).ConfigureAwait(false)).Contains(caller.UserId!)) return true;
            Employee? executive = await _Database.Employees.ReadAsync(proposal.TenantId!, executiveId, token).ConfigureAwait(false);
            if (executive?.OwnerUserId != null && String.Equals(executive.OwnerUserId, caller.UserId, StringComparison.Ordinal)) return true;
            OfficeMember? member = await _Database.OfficeMembers.ReadAsync(proposal.TenantId!, executiveId, caller.UserId!, token).ConfigureAwait(false);
            return member?.CanApprove == true;
        }

        /// <summary>
        /// Whether a caller may approve a proposal: one that is the caller's to answer, for an act the caller's own role covers.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the caller is in the approver set.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> MayApproveAsync(AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            return await MayDenyAsync(caller, proposal, token).ConfigureAwait(false)
                && AuthorityKindCatalog.Holds(LevelOf(proposal.ToolName), caller.IsAdmin, caller.IsTenantAdmin);
        }

        /// <summary>
        /// The query for the pending proposals a caller may approve.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The query, or null when the caller answers none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public static ProposalQuery? ForApprover(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!IsAnswerer(caller)) return null;
            return new ProposalQuery
            {
                TenantId = caller.TenantId,
                Status = ProposalStatusEnum.Pending,
                OpenAtUtc = DateTime.UtcNow,
                ApproverUserId = caller.UserId,
                ApproverIsAdmin = caller.IsAdmin || caller.IsTenantAdmin,
                ExcludeTools = McpToolAuthorizationRegistry.GetDeclaredTools().Where(t => !AuthorityKindCatalog.Holds(LevelOf(t), caller.IsAdmin, caller.IsTenantAdmin)).ToList()
            };
        }

        /// <summary>
        /// The people who may approve a proposal, for a reader to ask.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="nearest">True to name administrators only when nobody nearer may approve it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvers, at most 20.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<List<AuthorityApprover>> ListApproversAsync(Proposal proposal, bool nearest = false, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            string tenantId = proposal.TenantId!;
            PermissionLevel level = LevelOf(proposal.ToolName);
            List<AuthorityApprover> approvers = new List<AuthorityApprover>();
            string? executiveId = proposal.ExecutiveId ?? proposal.EmployeeId;
            if (executiveId != null)
            {
                Employee? executive = await _Database.Employees.ReadAsync(tenantId, executiveId, token).ConfigureAwait(false);
                await AddAsync(approvers, executive?.OwnerUserId, tenantId, level, "Owner of " + (executive?.Name ?? "the executive"), token).ConfigureAwait(false);
                EnumerationResult<OfficeMember> members = await _Database.OfficeMembers.EnumerateAsync(tenantId, executiveId, new EnumerationQuery(_MaxListed * 5), token).ConfigureAwait(false);
                foreach (OfficeMember member in members.Objects.Where(m => m.CanApprove)) await AddAsync(approvers, member.UserId, tenantId, level, "Approver of the office", token).ConfigureAwait(false);
            }

            foreach (string asker in await AskersAsync(proposal, token).ConfigureAwait(false)) await AddAsync(approvers, asker, tenantId, level, "Asked for it", token).ConfigureAwait(false);
            if (executiveId == null || nearest && approvers.Count > 0) return approvers;
            EnumerationResult<UserMaster> users = await _Database.Users.EnumerateAsync(tenantId, new EnumerationQuery(200) { Order = EnumerationOrderEnum.CreatedAscending }, token).ConfigureAwait(false);
            foreach (UserMaster user in users.Objects.Where(u => u.IsTenantAdmin || u.IsAdmin)) await AddAsync(approvers, user.Id, tenantId, level, "Tenant admin", token).ConfigureAwait(false);
            return approvers;
        }

        /// <summary>
        /// Where a person opens a proposal: its conversation, its mission, or the inbox.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>The path in the dashboard.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public static string HrefOf(Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (proposal.ConversationId.Length > 0) return "/conversations/" + proposal.ConversationId;
            if (String.Equals(proposal.ToolName, Organization.CompanyReorganizationService.AdoptTool, StringComparison.Ordinal)) return "/organization";
            return proposal.MissionId != null ? "/missions/" + proposal.MissionId : "/inbox";
        }

        /// <summary>
        /// The executive an employee works under: itself when it has an office, the nearest one above it that does, or else the
        /// top of its tree.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive's id, or null when there is no such employee.</returns>
        public async Task<string?> FindExecutiveAsync(string tenantId, string? employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) return null;
            Dictionary<string, Employee> chain = (await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false)).ToDictionary(e => e.Id, StringComparer.Ordinal);
            chain.Remove(employeeId, out Employee? at);
            while (at != null && !at.HasOffice && at.ParentEmployeeId != null && chain.Remove(at.ParentEmployeeId, out Employee? parent)) at = parent;
            return at?.Id;
        }

        /// <summary>
        /// Record what an approval of the proposal would be based on.
        /// </summary>
        /// <param name="proposal">Proposal to fill in.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task SetBasisAsync(Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            AuthorityToolArguments? args = AuthorityToolArguments.Read(proposal.ArgumentsText);
            if (args == null) return;
            AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(proposal.ToolName);
            string? missionId = args.MissionId;
            if (missionId == null && args.EntryId != null && requirement.Authority == AuthorityKindEnum.Land)
                missionId = (await _Database.MergeEntries.ReadAsync(proposal.TenantId!, args.EntryId, token).ConfigureAwait(false))?.MissionId;
            if (missionId != null && (requirement.Authority == AuthorityKindEnum.Land || requirement.Authority == AuthorityKindEnum.OpenPullRequest)) Set(proposal, ProposalBasisEnum.BranchHead, missionId);
            else if (missionId != null && proposal.ToolName == "restart_mission") Set(proposal, ProposalBasisEnum.MissionRun, missionId);
            else if (args.EmployeeId != null && requirement.ResourceType == "Employee") Set(proposal, ProposalBasisEnum.EmployeeRevision, args.EmployeeId);
            if (proposal.BasisKind.HasValue) proposal.BasisValue = await ReadBasisAsync(proposal, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Why an approval of the proposal can no longer be applied.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when nothing it is based on has moved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<string?> FindStaleAsync(Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);

            // Finished work still lands after the employee that asked for it has left.
            if (proposal.EmployeeId != null && proposal.Source == ProposalSourceEnum.Captain && proposal.OriginKey == null)
            {
                Employee? employee = await _Database.Employees.ReadAsync(proposal.TenantId!, proposal.EmployeeId, token).ConfigureAwait(false);
                if (employee == null || employee.Status == EmployeeStatusEnum.Retired) return "The employee that asked is retired.";
            }

            if (!proposal.BasisKind.HasValue || String.Equals(await ReadBasisAsync(proposal, token).ConfigureAwait(false), proposal.BasisValue, StringComparison.Ordinal)) return null;
            switch (proposal.BasisKind.Value)
            {
                case ProposalBasisEnum.BranchHead: return "The branch has other commits now than the ones you were asked about.";
                case ProposalBasisEnum.MissionRun: return "The mission has run again since you were asked.";
                default: return "The employee's definition has changed since you were asked.";
            }
        }

        /// <summary>
        /// The authority item that would have allowed the act, as narrow as the act, with how often the same ask was answered.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, or null when no item would let the employee do it without asking.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<StandingAllowPreview?> PreviewAllowAsync(Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (proposal.Source != ProposalSourceEnum.Captain || proposal.EmployeeId == null || proposal.OriginKey != null) return null;
            AuthorityGrantRequest? asked = AuthorityDelegation.ReadRequest(proposal);
            if (asked?.Kind != null) return await DescribeAllowAsync(proposal, asked.Kind.Value, asked.Scopes, token).ConfigureAwait(false);
            AuthContext employee = AuthContext.Authenticated(proposal.TenantId!, proposal.UserId ?? String.Empty, false, false, "Proposal");
            employee.EmployeeId = proposal.EmployeeId;
            employee.TurnId = proposal.TurnId;
            employee.ConversationId = proposal.ConversationId.Length > 0 ? proposal.ConversationId : null;
            employee.LineageId = proposal.LineageId;
            AuthorityDecision decision = await _Authority.EvaluateAsync(employee, AuthorityAct.ForTool(proposal.ToolName, proposal.ArgumentsText), null, token).ConfigureAwait(false);
            if (decision.Outcome != AuthorityOutcomeEnum.NeedsApproval || !decision.MissingKind.HasValue || decision.Reason == AuthorityReasonEnum.PersonBehindCannot) return null;
            return await DescribeAllowAsync(proposal, decision.MissingKind.Value, decision.MissingScopes, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The place a pending proposal's permission does not reach, with display names, when that is why it asks (OutOfScope).
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <param name="preview">Its standing allowance when already read, or null to read it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The named place, or null when the proposal does not ask for that reason or no place is known.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<List<AuthorityPlace>?> NameMissingPlaceAsync(Proposal proposal, StandingAllowPreview? preview, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (proposal.Status != ProposalStatusEnum.Pending || proposal.Reason != AuthorityReasonEnum.OutOfScope || !proposal.MissingKind.HasValue || String.IsNullOrEmpty(proposal.TenantId)) return null;
            preview ??= await PreviewAllowAsync(proposal, token).ConfigureAwait(false);
            if (preview == null || preview.Scopes.Count == 0) return null;
            return await new AuthorityPlaceNamer(_Database).NameAsync(proposal.TenantId, preview.Scopes, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a mission a proposal is about. Work of 1.x may have no tenant and belongs to the default one, like its proposal.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="missionId">Mission identifier, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The mission, or null when there is none in the tenant of the proposal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or proposal is null.</exception>
        public static async Task<Mission?> ReadMissionAsync(DatabaseDriver database, Proposal proposal, string? missionId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(proposal);
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            string tenantId = String.IsNullOrEmpty(mission?.TenantId) ? Constants.DefaultTenantId : mission.TenantId;
            return String.Equals(tenantId, proposal.TenantId, StringComparison.Ordinal) ? mission : null;
        }

        #endregion

        #region Private-Methods

        // A harness token counts here, because its owner may lend it the approval of one act; the person-only rule decides that.
        private static bool IsAnswerer(AuthContext caller)
        {
            return caller.IsAuthenticated && !CallerKinds.IsRun(caller) && !String.IsNullOrEmpty(caller.TenantId) && !String.IsNullOrEmpty(caller.UserId)
                && caller.CredentialKind != CredentialKindEnum.Harbor && caller.CredentialKind != CredentialKindEnum.Provisioning;
        }

        private async Task<StandingAllowPreview> DescribeAllowAsync(Proposal proposal, AuthorityKindEnum missing, List<AuthorityScope> scopes, CancellationToken token)
        {
            AuthorityKindDefinition kind = AuthorityKindCatalog.For(missing);
            ProposalTally tally = await _Database.Proposals.CountAnswersAsync(proposal.TenantId!, proposal.EmployeeId!, proposal.ToolName, token).ConfigureAwait(false);
            Employee? holder = await _Database.Employees.ReadAsync(proposal.TenantId!, proposal.EmployeeId!, token).ConfigureAwait(false);
            return new StandingAllowPreview
            {
                EmployeeId = proposal.EmployeeId!,
                EmployeeName = holder?.Name ?? proposal.EmployeeId!,
                Kind = kind.Kind,
                KindText = kind.Text,
                Scopes = scopes,
                RevokeHref = "/employees/" + proposal.EmployeeId + "?tab=authority",
                ApprovedBefore = tally.Approved,
                DeniedBefore = tally.Denied
            };
        }

        private static PermissionLevel LevelOf(string toolName)
        {
            return McpToolAuthorizationRegistry.GetOrDefault(toolName).Level;
        }

        private static void Set(Proposal proposal, ProposalBasisEnum kind, string reference)
        {
            proposal.BasisKind = kind;
            proposal.BasisReference = reference;
        }

        private async Task<string?> ReadBasisAsync(Proposal proposal, CancellationToken token)
        {
            if (proposal.BasisKind == ProposalBasisEnum.EmployeeRevision)
                return (await _Database.Employees.ReadAsync(proposal.TenantId!, proposal.BasisReference!, token).ConfigureAwait(false))?.CurrentRevisionId;
            Mission? mission = await ReadMissionAsync(_Database, proposal, proposal.BasisReference, token).ConfigureAwait(false);
            return proposal.BasisKind == ProposalBasisEnum.BranchHead ? mission?.CommitHash : mission?.StartedUtc?.ToString("O", CultureInfo.InvariantCulture);
        }

        private async Task<HashSet<string>> AskersAsync(Proposal proposal, CancellationToken token)
        {
            HashSet<string> askers = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(proposal.UserId)) askers.Add(proposal.UserId);
            if (!String.IsNullOrEmpty(proposal.LineageId) && _Authority.LineagePeople != null)
                askers.UnionWith(await _Authority.LineagePeople.ReadUserIdsAsync(proposal.TenantId!, proposal.LineageId, token).ConfigureAwait(false));
            return askers;
        }

        private async Task AddAsync(List<AuthorityApprover> approvers, string? userId, string tenantId, PermissionLevel level, string because, CancellationToken token)
        {
            if (String.IsNullOrEmpty(userId) || approvers.Count >= _MaxListed || approvers.Any(a => a.Id == userId)) return;
            if (!await _Authority.PersonCanAsync(userId, tenantId, level, token).ConfigureAwait(false)) return;
            UserMaster? user = await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false);
            if (user == null) return;
            string name = (user.FirstName + " " + user.LastName).Trim();
            approvers.Add(new AuthorityApprover { Kind = AuthorityApproverKindEnum.Person, Id = user.Id, Name = name.Length > 0 ? name : user.Email, Because = because });
        }

        #endregion
    }
}
