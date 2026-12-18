namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The vault as remote employees use it in a test: a secret store under a throwaway master key, and the outbound
    /// address policy with the networks a test allows its tenant.
    /// </summary>
    internal static class RemoteVault
    {
        /// <summary>
        /// A secret store under a master key of its own.
        /// </summary>
        internal static ISecretStore Store(DatabaseDriver database)
        {
            string keyFile = Path.Combine(TestTemp.NewDirectory("remote-vault"), "master.key");
            return new SecretStore(database, new SecretProtector(new MasterKeyProvider(null, "remote", keyFile)));
        }

        /// <summary>
        /// Allow a tenant exactly these private networks (none when empty).
        /// </summary>
        internal static async Task AllowAsync(DatabaseDriver database, IOutboundAddressPolicy policy, string tenantId, params string[] networks)
        {
            List<OutboundAllowedNetwork> rows = networks.Select(n => new OutboundAllowedNetwork { TenantId = tenantId, Network = n, AddedByUserId = "usr_remote" }).ToList();
            await database.OutboundAllowedNetworks.ReplaceAsync(tenantId, rows).ConfigureAwait(false);
            policy.Invalidate(tenantId);
        }
    }
}
