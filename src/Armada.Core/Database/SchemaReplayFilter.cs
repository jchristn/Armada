namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Which migrations a replay leaves out (AG-1.4). A replay proves that migrations can run again on the schema they built.
    /// One that names a table, column or index that was dropped or renamed since would build it again or fail, so it is
    /// skipped. A database in use never replays a recorded migration. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaReplayFilter
    {
        private readonly List<SchemaOperation> _Gone;

        private SchemaReplayFilter(List<SchemaOperation> gone)
        {
            _Gone = gone;
        }

        /// <summary>
        /// Find out what the schema no longer has.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="migrations">Declared migrations, whose steps hold the renames.</param>
        /// <param name="removals">Declared removals.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The filter.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal static async Task<SchemaReplayFilter> CreateAsync(SchemaStepContext context, IReadOnlyList<SchemaMigration> migrations, IReadOnlyList<SchemaRemoval> removals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(migrations);
            ArgumentNullException.ThrowIfNull(removals);
            List<SchemaOperation> candidates = removals.Select(r => r.Operation).ToList();
            foreach (SchemaOperation operation in migrations.SelectMany(m => m.Operations))
            {
                // A rename makes its old name go, so it is looked for as if it had been dropped.
                if (operation.Kind == SchemaOperationKindEnum.RenameTable) candidates.Add(SchemaOperation.DropTable(operation.Table));
                else if (operation.Kind == SchemaOperationKindEnum.RenameColumn) candidates.Add(SchemaOperation.DropColumn(operation.Table, operation.Name!));
                else if (operation.Kind == SchemaOperationKindEnum.DropIndex) candidates.Add(operation);
            }

            List<SchemaOperation> gone = new List<SchemaOperation>();
            foreach (SchemaOperation candidate in candidates)
            {
                if (await SchemaStepRunner.IsAppliedAsync(context, candidate, token).ConfigureAwait(false)) gone.Add(candidate);
            }

            return new SchemaReplayFilter(gone);
        }

        /// <summary>
        /// Whether a migration names something the schema no longer has.
        /// </summary>
        /// <param name="migration">Migration.</param>
        /// <returns>True to leave it out of the replay.</returns>
        /// <exception cref="ArgumentNullException">The migration is missing.</exception>
        internal bool Skips(SchemaMigration migration)
        {
            ArgumentNullException.ThrowIfNull(migration);
            if (_Gone.Count == 0) return false;
            foreach (string statement in migration.Statements)
            {
                HashSet<string> words = new HashSet<string>(SqlIdentifiers.Words(statement), StringComparer.OrdinalIgnoreCase);
                foreach (SchemaOperation gone in _Gone)
                {
                    bool named = gone.Kind == SchemaOperationKindEnum.DropIndex
                        ? words.Contains(gone.Name!)
                        : words.Contains(gone.Table) && (gone.Name == null || words.Contains(gone.Name));
                    if (named) return true;
                }
            }

            return false;
        }
    }
}
