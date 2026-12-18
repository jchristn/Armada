namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// The people that the lineage records, read from the database.
    /// </summary>
    public sealed class RecordedLineagePeople : ILineagePeople
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public RecordedLineagePeople(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<List<string>> ReadUserIdsAsync(string tenantId, string lineageId, CancellationToken token = default)
        {
            Lineage? lineage = await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage == null || !String.Equals(lineage.TenantId, tenantId, StringComparison.Ordinal)) return new List<string>();
            return lineage.People.Select(p => p.UserId).ToList();
        }
    }
}
