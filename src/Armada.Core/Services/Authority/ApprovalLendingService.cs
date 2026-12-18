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
    /// The approvals a person lends to a harness token of their own, and the record of each use. Thread safe.
    /// </summary>
    public sealed class ApprovalLendingService
    {
        #region Public-Members

        /// <summary>
        /// Event written for each approval a token gave for its owner.
        /// </summary>
        public const string DelegatedEvent = "approval.delegated";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly AuthorityNeedsReader _Needs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ApprovalLendingService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Needs = new AuthorityNeedsReader(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read what is lent to a credential.
        /// </summary>
        /// <param name="caller">Caller: the owner of the credential, or an admin over its tenant.</param>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lent kinds, expired ones included.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<AuthorityResult<LentApprovals>> ReadAsync(AuthContext caller, string credentialId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Credential? credential = await FindAsync(caller, credentialId, token).ConfigureAwait(false);
            if (credential == null) return NotFound(credentialId);
            return AuthorityResult<LentApprovals>.Success(await BuildAsync(credential.Id, token).ConfigureAwait(false));
        }

        /// <summary>
        /// Replace what is lent to a credential. Only its owner may, in a signed-in session.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="lent">The kinds. An empty list takes every kind back.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What is lent now.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<LentApprovals>> ReplaceAsync(AuthContext caller, string credentialId, LentApprovals lent, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (lent == null) throw new ArgumentNullException(nameof(lent));
            CollectionBounds.Validate(lent);
            Credential? credential = await FindAsync(caller, credentialId, token).ConfigureAwait(false);
            if (credential == null) return NotFound(credentialId);
            if (!CallerKinds.IsPerson(caller)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only a signed-in person may lend an approval to a token.");
            if (!String.Equals(credential.UserId, caller.UserId, StringComparison.Ordinal)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only the owner of a token may lend it an approval.");
            string? wrongKind = RefuseKind(credential);
            if (wrongKind != null && lent.Approvals.Count > 0) return Refuse(EmployeeWriteStatusEnum.Invalid, wrongKind);

            DateTime now = DateTime.UtcNow;
            List<LentApproval> before = await _Database.CredentialApprovals.EnumerateAsync(credential.Id, token).ConfigureAwait(false);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<LentApproval> stored = new List<LentApproval>();
            foreach (LentApproval approval in lent.Approvals)
            {
                if (approval == null || !Enum.IsDefined(approval.Kind)) return Refuse(EmployeeWriteStatusEnum.Invalid, "Each approval needs a Kind: " + String.Join(", ", Enum.GetNames<LendableApprovalEnum>()) + ".");
                string? vesselId = String.IsNullOrWhiteSpace(approval.VesselId) ? null : approval.VesselId.Trim();
                if (!seen.Add(approval.Kind + " " + vesselId)) return Refuse(EmployeeWriteStatusEnum.Invalid, approval.Kind + " is listed twice" + (vesselId == null ? "." : " for " + vesselId + "."));
                DateTime? expires = approval.ExpiresUtc?.ToUniversalTime();
                if (expires.HasValue && expires.Value <= now) return Refuse(EmployeeWriteStatusEnum.Invalid, "The expiry of " + approval.Kind + " has passed. Send a later one, or leave the kind out to take it back.");
                if (vesselId != null && await _Database.Vessels.ReadAsync(credential.TenantId, vesselId, token).ConfigureAwait(false) == null) return Refuse(EmployeeWriteStatusEnum.Invalid, "Vessel not found: " + vesselId + ".");
                stored.Add(new LentApproval
                {
                    Kind = approval.Kind,
                    VesselId = vesselId,
                    ExpiresUtc = expires,
                    LentByUserId = caller.UserId,
                    LentUtc = now,
                    LastUsedUtc = before.FirstOrDefault(b => b.Kind == approval.Kind && b.VesselId == vesselId)?.LastUsedUtc
                });
            }

            await _Database.CredentialApprovals.ReplaceAsync(credential.TenantId, credential.Id, stored, token).ConfigureAwait(false);
            return AuthorityResult<LentApprovals>.Success(await BuildAsync(credential.Id, token).ConfigureAwait(false));
        }

        /// <summary>
        /// Record that a token approved something for its owner: the event names the owner as the approver and the token as the
        /// way it came.
        /// </summary>
        /// <param name="caller">The harness token's caller.</param>
        /// <param name="act">The approval.</param>
        /// <param name="kind">Kind of approval used.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task RecordUseAsync(AuthContext caller, AuthorityAct act, LendableApprovalEnum kind, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (act == null) throw new ArgumentNullException(nameof(act));
            AuthorityToolArguments args = AuthorityToolArguments.Read(act.Json) ?? new AuthorityToolArguments();
            await _Database.CredentialApprovals.MarkUsedAsync(caller.CredentialId!, kind, DateTime.UtcNow, token).ConfigureAwait(false);
            ArmadaEvent used = new ArmadaEvent(DelegatedEvent, "A token approved for its owner: " + act.Name + ".")
            {
                TenantId = caller.TenantId,
                UserId = caller.UserId,
                EntityType = EntityTypeOf(kind),
                EntityId = args.ProposalId ?? args.DeploymentId ?? args.RequestId ?? args.MissionId,
                MissionId = args.MissionId,
                Payload = JsonSerializer.Serialize(new AuthorityEventPayload { UserId = caller.UserId, CredentialId = caller.CredentialId, ApprovalKind = kind, Tool = act.Name })
            };
            await _Database.Events.CreateAsync(used, token).ConfigureAwait(false);
        }

        #endregion

        #region Internal-Methods

        internal async Task<List<LentApproval>> ReadActiveAsync(AuthContext caller, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.CredentialId)) return new List<LentApproval>();
            Credential? credential = await _Database.Credentials.ReadByIdAsync(caller.CredentialId, token).ConfigureAwait(false);
            if (credential == null || !credential.Active || !String.Equals(credential.UserId, caller.UserId, StringComparison.Ordinal) || RefuseKind(credential) != null) return new List<LentApproval>();
            DateTime now = DateTime.UtcNow;
            return (await _Database.CredentialApprovals.EnumerateAsync(credential.Id, token).ConfigureAwait(false))
                .Where(a => String.Equals(a.LentByUserId, credential.UserId, StringComparison.Ordinal) && (!a.ExpiresUtc.HasValue || a.ExpiresUtc.Value > now)).ToList();
        }

        internal async Task<bool> CoversAsync(AuthContext caller, LendableApprovalEnum kind, string? json, CancellationToken token)
        {
            List<LentApproval> lent = (await ReadActiveAsync(caller, token).ConfigureAwait(false)).Where(a => a.Kind == kind).ToList();
            if (lent.Count == 0) return false;
            AuthorityToolArguments? args = AuthorityToolArguments.Read(json);
            if (args == null) return false;
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            Proposal? proposal = null;
            if (kind == LendableApprovalEnum.Proposal)
            {
                if (String.IsNullOrEmpty(args.ProposalId)) return false;
                proposal = await _Database.Proposals.ReadAsync(tenantId, args.ProposalId, token).ConfigureAwait(false);
                if (proposal == null || Stands(proposal.ToolName)) return false;
            }

            if (lent.Any(a => a.VesselId == null)) return true;
            string? vesselId = await VesselOfAsync(kind, args, proposal, tenantId, token).ConfigureAwait(false);
            return vesselId != null && lent.Any(a => String.Equals(a.VesselId, vesselId, StringComparison.Ordinal));
        }

        #endregion

        #region Private-Methods

        // An approval that leaves something standing is a person's: an employee made or changed, how Armada is set up, or an authority.
        private static bool Stands(string toolName)
        {
            AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(toolName);
            return requirement.ActionClass == null || requirement.Audience != ToolAudienceEnum.Anyone || requirement.ActionClass == ToolActionClassEnum.Administer || requirement.ActionClass == ToolActionClassEnum.Approve
                || requirement.Authority == AuthorityKindEnum.Hire || requirement.Authority == AuthorityKindEnum.Retune;
        }

        // For the merge of AG-2.6: refuse here when the credential's kind is stored and is not Harness. Until then every
        // credential of a person counts as one, because its kind is not known.
        private static string? RefuseKind(Credential credential)
        {
            return String.IsNullOrEmpty(credential.UserId) || credential.Kind != CredentialKindEnum.Harness
                ? "Only a harness token that belongs to a person can be lent an approval. Create one with armada token create --kind harness."
                : null;
        }

        private async Task<string?> VesselOfAsync(LendableApprovalEnum kind, AuthorityToolArguments args, Proposal? proposal, string tenantId, CancellationToken token)
        {
            switch (kind)
            {
                case LendableApprovalEnum.Proposal:
                    return await _Needs.ReadVesselIdAsync(proposal!.ArgumentsText, tenantId, token).ConfigureAwait(false);
                case LendableApprovalEnum.Deployment:
                    if (String.IsNullOrEmpty(args.DeploymentId)) return null;
                    Deployment? deployment = await _Database.Deployments.ReadAsync(args.DeploymentId, new DeploymentQuery { TenantId = tenantId }, token).ConfigureAwait(false);
                    return deployment?.VesselId;
                case LendableApprovalEnum.MissionReview:
                    if (String.IsNullOrEmpty(args.MissionId)) return null;
                    return (await _Database.Missions.ReadAsync(tenantId, args.MissionId, token).ConfigureAwait(false))?.VesselId;
                default:
                    if (String.IsNullOrEmpty(args.RequestId)) return null;
                    CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(args.RequestId, token).ConfigureAwait(false);
                    return request != null && String.Equals(request.TenantId, tenantId, StringComparison.Ordinal) ? request.VesselId : null;
            }
        }

        private static string EntityTypeOf(LendableApprovalEnum kind)
        {
            switch (kind)
            {
                case LendableApprovalEnum.Proposal: return "proposal";
                case LendableApprovalEnum.Deployment: return "deployment";
                case LendableApprovalEnum.MissionReview: return "mission";
                default: return "cli_permission_request";
            }
        }

        private async Task<Credential?> FindAsync(AuthContext caller, string credentialId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(credentialId)) return null;
            Credential? credential = await _Database.Credentials.ReadByIdAsync(credentialId, token).ConfigureAwait(false);
            if (credential == null || caller.IsAdmin) return credential;
            if (!String.Equals(credential.TenantId, caller.TenantId, StringComparison.Ordinal)) return null;
            return caller.IsTenantAdmin || String.Equals(credential.UserId, caller.UserId, StringComparison.Ordinal) ? credential : null;
        }

        private async Task<LentApprovals> BuildAsync(string credentialId, CancellationToken token)
        {
            return new LentApprovals { CredentialId = credentialId, Approvals = await _Database.CredentialApprovals.EnumerateAsync(credentialId, token).ConfigureAwait(false) };
        }

        private static AuthorityResult<LentApprovals> NotFound(string credentialId)
        {
            return Refuse(EmployeeWriteStatusEnum.NotFound, "Credential not found: " + credentialId + ".");
        }

        private static AuthorityResult<LentApprovals> Refuse(EmployeeWriteStatusEnum status, string message)
        {
            return AuthorityResult<LentApprovals>.Fail(status, message);
        }

        #endregion
    }
}
