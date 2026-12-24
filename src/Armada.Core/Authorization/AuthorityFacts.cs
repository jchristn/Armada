namespace Armada.Core.Authorization
{
    using Armada.Core.Enums;

    /// <summary>
    /// Everything <see cref="AuthorityDecisionTable"/> decides from. AuthorityService gathers it.
    /// </summary>
    public sealed class AuthorityFacts
    {
        /// <summary>
        /// Who calls.
        /// </summary>
        public AuthorityCallerEnum Caller { get; set; } = AuthorityCallerEnum.Personal;

        /// <summary>
        /// Whether the tool, route or command is declared for this kind of caller.
        /// </summary>
        public bool IsDeclared { get; set; } = true;

        /// <summary>
        /// Whether the act only returns information.
        /// </summary>
        public bool IsRead { get; set; } = false;

        /// <summary>
        /// Who the tool is for.
        /// </summary>
        public ToolAudienceEnum Audience { get; set; } = ToolAudienceEnum.Anyone;

        /// <summary>
        /// Whether the call is a person-only act.
        /// </summary>
        public bool IsPersonOnly { get; set; } = false;

        /// <summary>
        /// Whether the act needs an elevation from this session.
        /// </summary>
        public bool NeedsElevation { get; set; } = false;

        /// <summary>
        /// Whether the session's elevation is fresh.
        /// </summary>
        public bool IsElevated { get; set; } = false;

        /// <summary>
        /// Whether the owner lent this harness token the kind of approval.
        /// </summary>
        public bool IsLent { get; set; } = false;

        /// <summary>
        /// Whether the onboarding service may do the act.
        /// </summary>
        public bool AllowsProvisioning { get; set; } = false;

        /// <summary>
        /// Whether the caller's role covers the declared permission.
        /// </summary>
        public bool HasRole { get; set; } = false;

        /// <summary>
        /// Where the employee that the act changes stands.
        /// </summary>
        public AuthorityTargetEnum Target { get; set; } = AuthorityTargetEnum.None;

        /// <summary>
        /// Whether a freeze holds the employee that would answer what waits for it.
        /// </summary>
        public bool IsFrozen { get; set; } = false;

        /// <summary>
        /// Whether the act stops work with a freeze.
        /// </summary>
        public bool IsFreeze { get; set; } = false;

        /// <summary>
        /// Whether the tool belongs to the duty of the run.
        /// </summary>
        public bool IsDutyTool { get; set; } = false;

        /// <summary>
        /// Whether every person whose message opened the lineage could do the act.
        /// </summary>
        public bool PersonBehindCan { get; set; } = true;

        /// <summary>
        /// Whether the employee directs others, holds an authority or runs a turn.
        /// </summary>
        public bool Directs { get; set; } = false;

        /// <summary>
        /// What the employee's items say.
        /// </summary>
        public AuthorityCoverageEnum Coverage { get; set; } = AuthorityCoverageEnum.NoKind;

        /// <summary>
        /// Whether the act runs a command on a Harbor that another person owns, or that has no owner, and the caller is no
        /// server administrator.
        /// </summary>
        public bool OnForeignHarbor { get; set; } = false;

        /// <summary>
        /// Whether a person asks through the remote-access Proxy for an act that stays at the Admiral.
        /// </summary>
        public bool IsRelayed { get; set; } = false;

        /// <summary>
        /// Whether a person asks for an act that stays at the Admiral while somebody outside the tenant changed their account
        /// and its hold has not ended.
        /// </summary>
        public bool IsAccountHeld { get; set; } = false;

        /// <summary>
        /// Whether the act concerns the whole server, so that only a server administrator may do it.
        /// </summary>
        public bool IsServerWide { get; set; } = false;
    }
}
