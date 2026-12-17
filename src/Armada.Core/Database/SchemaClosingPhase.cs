namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The end of a schema upgrade (AG-1.6): after the last numbered migration, one transaction verifies everything that is
    /// about to go and then drops every entry of the removal list that still exists. Either all of it is dropped or none.
    /// It runs on every start and does nothing once the list is worked off, so an interrupted upgrade finishes on the next
    /// start and a line added later also reaches a database that has recorded every migration. Stateless and thread safe.
    /// </summary>
    internal static class SchemaClosingPhase
    {
        /// <summary>
        /// Entries that still exist in the database.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="removals">Declared removals, in order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The entries still to drop, in order.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal static async Task<List<SchemaRemoval>> FindPendingAsync(SchemaStepContext context, IReadOnlyList<SchemaRemoval> removals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(removals);
            List<SchemaRemoval> pending = new List<SchemaRemoval>();
            foreach (SchemaRemoval removal in removals)
            {
                if (!await SchemaStepRunner.IsAppliedAsync(context, removal.Operation, token).ConfigureAwait(false)) pending.Add(removal);
            }

            return pending;
        }

        /// <summary>
        /// Verify, then drop. The caller opens the transaction, commits it when this returns and rolls it back when it throws.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="removals">Declared removals, in order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The entries dropped.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="InvalidOperationException">There is no transaction, or an entry cannot be dropped.</exception>
        /// <exception cref="SchemaVerificationException">Moved data does not match; nothing was dropped.</exception>
        internal static async Task<List<SchemaRemoval>> RunAsync(SchemaStepContext context, IReadOnlyList<SchemaRemoval> removals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.Transaction == null) throw new InvalidOperationException("The closing phase needs a transaction.");
            List<SchemaRemoval> pending = await FindPendingAsync(context, removals, token).ConfigureAwait(false);

            // Every verification runs before the first drop, also after one has failed, so that one start reports them all.
            List<string> failed = new List<string>();
            List<string> mismatches = new List<string>();
            foreach (ISchemaVerification verification in pending.Where(r => r.Verification != null).Select(r => r.Verification!).Distinct())
            {
                List<string> found = await verification.VerifyAsync(context, token).ConfigureAwait(false);
                if (found.Count == 0) continue;
                failed.Add(verification.Name);
                mismatches.AddRange(found);
            }

            if (failed.Count > 0) throw new SchemaVerificationException(string.Join(", ", failed), mismatches);

            foreach (SchemaRemoval removal in pending)
                await SchemaStepRunner.RunAsync(context, removal.Operation, token).ConfigureAwait(false);
            return pending;
        }
    }
}
