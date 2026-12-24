namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// What Armada answers when a caller asks for an act. The first row that applies decides, so the rows that nothing can
    /// override come first. The last row applies to everything, and it asks a person. AuthorityService is its one reader.
    /// </summary>
    public static class AuthorityDecisionTable
    {
        #region Public-Members

        /// <summary>
        /// Code of an act outside the caller's authority.
        /// </summary>
        public const string AuthorityRequiredCode = "AuthorityRequired";

        /// <summary>
        /// Code of an act that only a signed-in person may do.
        /// </summary>
        public const string PersonOnlyCode = "PersonOnly";

        /// <summary>
        /// Code of an act that needs a fresh elevation.
        /// </summary>
        public const string ElevationRequiredCode = "ElevationRequired";

        /// <summary>
        /// Code of an act that waits because somebody outside the tenant changed the account of the person who asks.
        /// </summary>
        public const string AccountHeldCode = "AccountHeld";

        /// <summary>
        /// Code of an act that a freeze holds.
        /// </summary>
        public const string FrozenCode = "Frozen";

        /// <summary>
        /// Code of a command on a Harbor that the caller does not own.
        /// </summary>
        public const string HarborOwnerOnlyCode = "HarborOwnerOnly";

        /// <summary>
        /// Code of a server-wide act that the run of an employee asked for. Only a server administrator does it, and nothing waits.
        /// </summary>
        public const string ServerAdminOnlyCode = "ServerAdminOnly";

        /// <summary>
        /// The rows, in the order they are tried.
        /// </summary>
        public static IReadOnlyList<AuthorityDecisionRow> Rows
        {
            get { return _Rows; }
        }

        #endregion

        #region Private-Members

        private static readonly IReadOnlyList<AuthorityDecisionRow> _Rows = Build();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The row that decides.
        /// </summary>
        /// <param name="facts">Facts.</param>
        /// <returns>The first row that applies.</returns>
        /// <exception cref="ArgumentNullException">Thrown when facts is null.</exception>
        public static AuthorityDecisionRow Find(AuthorityFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return _Rows.First(r => r.Matches(facts));
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<AuthorityDecisionRow> Build()
        {
            const AuthorityOutcomeEnum allowed = AuthorityOutcomeEnum.Allowed;
            const AuthorityOutcomeEnum asks = AuthorityOutcomeEnum.NeedsApproval;
            const AuthorityOutcomeEnum refused = AuthorityOutcomeEnum.Refused;
            return new List<AuthorityDecisionRow>
            {
                // What no authority and no approval changes.
                new AuthorityDecisionRow("An employee asks for a person's act, or calls a tool for people", f => IsEmployee(f) && (f.IsPersonOnly || f.Audience == ToolAudienceEnum.PeopleOnly), refused, AuthorityReasonEnum.PersonOnly, PersonOnlyCode),
                new AuthorityDecisionRow("An employee calls something with no declaration", f => IsEmployee(f) && !f.IsDeclared, refused, AuthorityReasonEnum.Undeclared),
                // No tenant admin may approve such an act and no server administrator reads the tenant's proposals, so asking would wait for nobody.
                new AuthorityDecisionRow("An employee asks for an act that concerns the whole server", f => IsEmployee(f) && f.IsServerWide, refused, AuthorityReasonEnum.ServerAdminOnly, ServerAdminOnlyCode),
                new AuthorityDecisionRow("A run calls a tool for runs", f => IsEmployee(f) && f.Audience == ToolAudienceEnum.RunsOnly, allowed, AuthorityReasonEnum.RunPlumbing),
                new AuthorityDecisionRow("A frozen employee would answer what waits for it", f => IsEmployee(f) && f.Audience == ToolAudienceEnum.Holder && f.IsFrozen, refused, AuthorityReasonEnum.Frozen, FrozenCode),
                new AuthorityDecisionRow("A run answers what waits for it, which the service checks", f => IsEmployee(f) && f.Audience == ToolAudienceEnum.Holder, allowed, AuthorityReasonEnum.RunPlumbing),
                new AuthorityDecisionRow("Anyone else calls a tool for runs", f => f.Audience == ToolAudienceEnum.RunsOnly, refused, AuthorityReasonEnum.RunsOnly),

                // People and their credentials: the role, then the person-only rule.
                new AuthorityDecisionRow("The caller's role does not cover the act", f => !IsEmployee(f) && !f.HasRole, refused, AuthorityReasonEnum.RoleRequired),
                new AuthorityDecisionRow("The act runs a command on a Harbor the caller does not own, and the caller is no server admin", f => f.OnForeignHarbor, refused, AuthorityReasonEnum.ForeignHarbor, HarborOwnerOnlyCode),
                new AuthorityDecisionRow("A harness token does what its owner lent it", f => f.IsPersonOnly && f.Caller == AuthorityCallerEnum.Harness && f.IsLent, allowed, AuthorityReasonEnum.LentApproval),
                new AuthorityDecisionRow("The onboarding service does what it exists for", f => f.IsPersonOnly && f.Caller == AuthorityCallerEnum.Provisioning && f.AllowsProvisioning, allowed, AuthorityReasonEnum.ProvisioningCredential),
                new AuthorityDecisionRow("A credential asks for a person's act", f => f.IsPersonOnly && f.Caller != AuthorityCallerEnum.Person, refused, AuthorityReasonEnum.PersonOnly, PersonOnlyCode),
                new AuthorityDecisionRow("A person asks through the remote-access Proxy for an act that stays at the Admiral", f => f.IsPersonOnly && f.IsRelayed, refused, AuthorityReasonEnum.Relayed, PersonOnlyCode),
                new AuthorityDecisionRow("A person whose account somebody outside the tenant changed asks for an act that stays at the Admiral", f => f.IsPersonOnly && f.IsAccountHeld, refused, AuthorityReasonEnum.AccountHeld, AccountHeldCode),
                new AuthorityDecisionRow("A person asks for an act that needs an elevation, without one", f => f.IsPersonOnly && f.NeedsElevation && !f.IsElevated, refused, AuthorityReasonEnum.ElevationRequired, ElevationRequiredCode),
                new AuthorityDecisionRow("A person does a person's act", f => f.IsPersonOnly, allowed, AuthorityReasonEnum.SignedInPerson),
                new AuthorityDecisionRow("The caller's role covers the act", f => !IsEmployee(f), allowed, AuthorityReasonEnum.CallerPermission),

                // Employees: the tree, the duty, the person behind, the items.
                new AuthorityDecisionRow("An employee would change itself or one above it", f => !f.IsRead && f.Target == AuthorityTargetEnum.OwnDefinition, refused, AuthorityReasonEnum.OwnDefinition),
                new AuthorityDecisionRow("An employee would change one outside its subtree", f => !f.IsRead && f.Target == AuthorityTargetEnum.Outside, refused, AuthorityReasonEnum.OutsideSubtree),
                new AuthorityDecisionRow("The tool belongs to the duty of the run", f => f.IsDutyTool, allowed, AuthorityReasonEnum.DutyTool),
                new AuthorityDecisionRow("A person behind the lineage could not do it", f => !f.PersonBehindCan, asks, AuthorityReasonEnum.PersonBehindCannot, AuthorityRequiredCode),
                new AuthorityDecisionRow("An employee freezes one below it", f => f.IsFreeze && f.Target == AuthorityTargetEnum.Below, allowed, AuthorityReasonEnum.FreezeBelow),
                new AuthorityDecisionRow("An item covers the act", f => f.Coverage == AuthorityCoverageEnum.Covered, allowed, AuthorityReasonEnum.CoveredByItem),
                new AuthorityDecisionRow("An employee that directs reads", f => f.IsRead && f.Coverage == AuthorityCoverageEnum.NoKind && f.Directs, allowed, AuthorityReasonEnum.ReadByDirector),
                new AuthorityDecisionRow("An employee that does stage work reads beyond its duty", f => f.IsRead && f.Coverage == AuthorityCoverageEnum.NoKind, refused, AuthorityReasonEnum.NotInDuty),
                new AuthorityDecisionRow("The employee holds no such authority", f => f.Coverage == AuthorityCoverageEnum.NotGranted, asks, AuthorityReasonEnum.NotGranted, AuthorityRequiredCode),
                new AuthorityDecisionRow("The authority does not reach the act", f => f.Coverage == AuthorityCoverageEnum.OutOfScope, asks, AuthorityReasonEnum.OutOfScope, AuthorityRequiredCode),
                new AuthorityDecisionRow("The act would pass a limit", f => f.Coverage == AuthorityCoverageEnum.LimitReached, asks, AuthorityReasonEnum.LimitReached, AuthorityRequiredCode),
                new AuthorityDecisionRow("The run read untrusted content before an outward post", f => f.Coverage == AuthorityCoverageEnum.ReadUntrusted, asks, AuthorityReasonEnum.ReadUntrusted, AuthorityRequiredCode),
                new AuthorityDecisionRow("The authority has expired", f => f.Coverage == AuthorityCoverageEnum.Expired, asks, AuthorityReasonEnum.Expired, AuthorityRequiredCode),
                new AuthorityDecisionRow("The authority stopped with its grantor's right", f => f.Coverage == AuthorityCoverageEnum.GrantorLostRights, asks, AuthorityReasonEnum.GrantorLostRights, AuthorityRequiredCode),
                new AuthorityDecisionRow("No authority kind covers the act", f => true, asks, AuthorityReasonEnum.NoKindCovers, AuthorityRequiredCode)
            }.AsReadOnly();
        }

        private static bool IsEmployee(AuthorityFacts facts)
        {
            return facts.Caller == AuthorityCallerEnum.Employee;
        }

        #endregion
    }
}
