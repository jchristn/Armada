namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Whose organization a run belongs to, which decides who answers its command prompts.
    /// </summary>
    public static class CliPermissionOrganization
    {
        /// <summary>
        /// The executive at the root of a lineage: the one it started with, or the one that caused it.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null for work a person dispatched directly.</returns>
        /// <exception cref="ArgumentNullException">The database is missing.</exception>
        public static async Task<string?> ExecutiveOfAsync(DatabaseDriver database, string? lineageId, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (String.IsNullOrEmpty(lineageId)) return null;
            Lineage? lineage = await database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage == null || lineage.RootEmployeeId != null || String.IsNullOrEmpty(lineage.RootLineageId) || lineage.RootLineageId == lineage.Id) return lineage?.RootEmployeeId;
            return (await database.Lineages.ReadAsync(lineage.RootLineageId, token).ConfigureAwait(false))?.RootEmployeeId;
        }
    }
}
