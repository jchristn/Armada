namespace Armada.Core.Services.Authority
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
    /// What an employee may read outside its own team: the teams its active ReadAcross authority names.
    /// </summary>
    internal sealed class ReadAcrossScope
    {
        /// <summary>
        /// Whether it reads every organization of its tenant.
        /// </summary>
        internal bool Everything { get; private set; } = false;

        /// <summary>
        /// Ids of the employees at the top of the teams it reads.
        /// </summary>
        internal List<string> Tops { get; } = new List<string>();

        /// <summary>
        /// Read it. Without an authority service it is empty.
        /// </summary>
        internal static async Task<ReadAcrossScope> ReadAsync(DatabaseDriver database, AuthorityService? authority, string tenantId, string employeeId, CancellationToken token)
        {
            ReadAcrossScope scope = new ReadAcrossScope();
            if (authority == null) return scope;
            List<AuthorityItem> held = (await database.AuthorityItems.EnumerateHeldAsync(tenantId, employeeId, token).ConfigureAwait(false)).Where(i => i.Kind == AuthorityKindEnum.ReadAcross).ToList();
            if (held.Count > 0) await authority.ResolveAsync(held, DateTime.UtcNow, token).ConfigureAwait(false);
            foreach (AuthorityItem item in held.Where(i => i.State == AuthorityItemStateEnum.Active))
            {
                // An item with no scope, or with any, reads the whole tenant.
                List<string> values = item.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.Subtree).Select(s => s.Value).ToList();
                if (values.Count == 0 || values.Contains(AuthorityScope.Any)) scope.Everything = true;
                else scope.Tops.AddRange(values);
            }

            return scope;
        }
    }
}
