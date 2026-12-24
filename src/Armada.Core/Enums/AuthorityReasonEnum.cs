namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why AuthorityService answered as it did. One row of AuthorityDecisionTable gives each reason.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityReasonEnum
    {
        /// <summary>The caller's own permission covers the act.</summary>
        CallerPermission,

        /// <summary>A signed-in person does a person-only act.</summary>
        SignedInPerson,

        /// <summary>The owner of the harness token lent it this kind of approval.</summary>
        LentApproval,

        /// <summary>The onboarding service creates an account on a hosted Admiral.</summary>
        ProvisioningCredential,

        /// <summary>The tool exists for runs only, and a run calls it.</summary>
        RunPlumbing,

        /// <summary>The tool belongs to the duty of the run.</summary>
        DutyTool,

        /// <summary>An authority item covers the act.</summary>
        CoveredByItem,

        /// <summary>A read by an employee that directs others or runs a turn.</summary>
        ReadByDirector,

        /// <summary>An employee may stop the work of the employees below it.</summary>
        FreezeBelow,

        /// <summary>A freeze holds the employee, its lineage, its organization or the tenant.</summary>
        Frozen,

        /// <summary>The tool has no declaration.</summary>
        Undeclared,

        /// <summary>Only a signed-in person may do it.</summary>
        PersonOnly,

        /// <summary>The act needs fresh proof that its person is present.</summary>
        ElevationRequired,

        /// <summary>The act stays at the Admiral and the request came through the remote-access Proxy.</summary>
        Relayed,

        /// <summary>The act stays at the Admiral and somebody outside the tenant changed the person's account.</summary>
        AccountHeld,

        /// <summary>The caller's role does not allow the act.</summary>
        RoleRequired,

        /// <summary>The act concerns the whole server, and the run of an employee never acts with a server administrator's rights.</summary>
        ServerAdminOnly,

        /// <summary>The act runs a command on a Harbor that the caller does not own, and the caller is no server administrator.</summary>
        ForeignHarbor,

        /// <summary>The tool exists for runs only, and the caller is no run.</summary>
        RunsOnly,

        /// <summary>The act changes the employee itself or one above it.</summary>
        OwnDefinition,

        /// <summary>The act concerns an employee that is not below the caller.</summary>
        OutsideSubtree,

        /// <summary>The tool is not among the tools of the duty of the run.</summary>
        NotInDuty,

        /// <summary>A person whose message opened the lineage could not do it themselves.</summary>
        PersonBehindCannot,

        /// <summary>The employee holds no authority of this kind.</summary>
        NotGranted,

        /// <summary>The employee holds the authority, and its scope does not reach the act.</summary>
        OutOfScope,

        /// <summary>The act would pass a limit of the authority item.</summary>
        LimitReached,

        /// <summary>The run has read untrusted content, and the authority item does not allow an outward post after that.</summary>
        ReadUntrusted,

        /// <summary>The authority item that covered the act has expired.</summary>
        Expired,

        /// <summary>The person who granted the authority can no longer do the act, so the item stopped.</summary>
        GrantorLostRights,

        /// <summary>No authority kind covers the act, so a person approves it each time.</summary>
        NoKindCovers
    }
}
