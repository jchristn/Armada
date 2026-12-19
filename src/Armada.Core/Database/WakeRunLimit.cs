namespace Armada.Core.Database
{
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;

    /// <summary>
    /// The SQL that holds a tenant to its number of wakes at work. A turn that a wake started counts until it ends, also after the
    /// wake reported its outcome, and a wake that dispatches counts while it does. Whatever starts one locks the tenant, counts and
    /// starts in one transaction, so two starts never both see the last place.
    /// </summary>
    internal static class WakeRunLimit
    {
        /// <summary>
        /// How many are at work in the tenant of parameter @wake_tenant.
        /// </summary>
        internal const string AtWork = "((SELECT COUNT(DISTINCT rt.id) FROM turns rt JOIN wakes rw ON rw.inbox_item_id = rt.inbox_item_id WHERE rt.state = 'Running' AND rw.tenant_id = @wake_tenant)"
            + " + (SELECT COUNT(*) FROM wakes dw WHERE dw.tenant_id = @wake_tenant AND dw.state = 'Running' AND dw.inbox_item_id IS NULL))";

        /// <summary>
        /// Hold the tenant's row until the transaction ends.
        /// </summary>
        internal static async Task LockAsync(BlackBoxSqlDialect sql, DbConnection connection, DbTransaction transaction, string tenantId, CancellationToken token)
        {
            await sql.ExecuteAsync(connection, transaction, "UPDATE tenants SET name = name WHERE id = @wake_tenant;", cmd => sql.Add(cmd, "@wake_tenant", tenantId), token).ConfigureAwait(false);
        }
    }
}
