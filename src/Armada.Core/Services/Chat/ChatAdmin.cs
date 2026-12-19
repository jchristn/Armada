namespace Armada.Core.Services.Chat
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What the services of chat share: who may set chat up, which tenant a caller reads, and the audit row of each change.
    /// </summary>
    internal static class ChatAdmin
    {
        internal const string ConnectAct = "connect Armada to a chat service";

        internal const string LinkAct = "link a chat channel";

        internal const string AccountAct = "link a chat account";

        // A signed-in admin of the tenant, and nobody else: a connection opens Armada to a place outside it.
        internal static string RequireAdmin(AuthContext caller, string act)
        {
            PersonProof.Require(caller, act);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) throw new UnauthorizedAccessException("Only an admin of the tenant may " + act + ".");
            return TenantOf(caller);
        }

        internal static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? throw new UnauthorizedAccessException("The caller has no tenant.") : caller.TenantId;
        }

        internal static Task AuditAsync(DatabaseDriver database, AuthContext caller, string tenantId, string tool, string subjectId, string summary, CancellationToken token)
        {
            return database.AgentActs.CreateAsync(new[]
            {
                new AgentAct
                {
                    TenantId = tenantId, UserId = caller.UserId, Tool = tool, SubjectId = subjectId, Decision = AgentActDecisionEnum.Allowed,
                    Result = AgentActResultEnum.Succeeded, Summary = summary
                }
            }, token);
        }
    }
}
