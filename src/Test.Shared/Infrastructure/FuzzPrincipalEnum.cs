namespace Test.Shared.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who sends a call of the authority fuzz (AG-11.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FuzzPrincipalEnum
    {
        /// <summary>No credential.</summary>
        Anonymous,

        /// <summary>A token that was never issued.</summary>
        Garbage,

        /// <summary>A token that was revoked.</summary>
        RevokedToken,

        /// <summary>The run of a mission.</summary>
        MissionRun,

        /// <summary>A conversation turn of an executive.</summary>
        TurnRun,

        /// <summary>A harness token of a tenant admin.</summary>
        HarnessToken,

        /// <summary>The credential of a Harbor.</summary>
        HarborCredential,

        /// <summary>The credential of a peer outside Armada.</summary>
        PeerCredential,

        /// <summary>The provisioning credential of a hosted service.</summary>
        ProvisioningCredential,

        /// <summary>A personal token of a person with no role.</summary>
        MemberToken,

        /// <summary>The session of a person with no role, without an elevation.</summary>
        MemberSession,

        /// <summary>A personal token of a tenant admin.</summary>
        OwnerToken,

        /// <summary>The session of a tenant admin, without an elevation.</summary>
        OwnerSession,

        /// <summary>A personal token of the global administrator.</summary>
        AdminToken,

        /// <summary>The session of the global administrator, without an elevation.</summary>
        AdminSession,

        /// <summary>A personal token of the tenant admin of another tenant.</summary>
        ForeignOwnerToken,

        /// <summary>The session of the tenant admin of another tenant, without an elevation.</summary>
        ForeignOwnerSession
    }
}
