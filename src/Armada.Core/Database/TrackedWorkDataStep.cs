namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Lets a row of tracked_work do without a conversation. SQLite cannot change a column, so there the table is written anew
    /// with the same columns, key and indexes.
    /// </summary>
    internal sealed class TrackedWorkDataStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name { get; } = "let tracked work do without a conversation";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        #endregion

        #region Private-Members

        private const string _Columns = "id, tenant_id, user_id, conversation_id, entity_type, entity_id, title, status, state, snapshot_hash, last_change_utc, completed_utc, created_utc, last_update_utc";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.Provider == DatabaseTypeEnum.Postgresql)
            {
                await context.ExecuteAsync("ALTER TABLE tracked_work ALTER COLUMN conversation_id DROP NOT NULL", token).ConfigureAwait(false);
                return;
            }

            if (await context.CountAsync("SELECT COUNT(*) FROM pragma_table_info('tracked_work') WHERE name = 'conversation_id' AND \"notnull\" = 1", token).ConfigureAwait(false) == 0) return;
            long before = await context.CountAsync("SELECT COUNT(*) FROM tracked_work", token).ConfigureAwait(false);
            await context.ExecuteAsync("CREATE TABLE tracked_work_new (id TEXT NOT NULL PRIMARY KEY, tenant_id TEXT NOT NULL, user_id TEXT, conversation_id TEXT, entity_type TEXT NOT NULL, entity_id TEXT NOT NULL, "
                + "title TEXT NOT NULL, status TEXT, state TEXT NOT NULL, snapshot_hash TEXT, last_change_utc TEXT, completed_utc TEXT, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL, "
                + "FOREIGN KEY (conversation_id) REFERENCES conversations(id) ON DELETE CASCADE)", token).ConfigureAwait(false);
            await context.ExecuteAsync("INSERT INTO tracked_work_new (" + _Columns + ") SELECT " + _Columns + " FROM tracked_work", token).ConfigureAwait(false);
            long after = await context.CountAsync("SELECT COUNT(*) FROM tracked_work_new", token).ConfigureAwait(false);
            if (after != before) throw new SchemaVerificationException(Name, new[] { "The new tracked_work holds " + after + " of " + before + " rows." });

            await context.ExecuteAsync("DROP TABLE tracked_work", token).ConfigureAwait(false);
            await context.ExecuteAsync("ALTER TABLE tracked_work_new RENAME TO tracked_work", token).ConfigureAwait(false);
            await context.ExecuteAsync("CREATE UNIQUE INDEX idx_tracked_work_conversation_entity ON tracked_work(conversation_id, entity_type, entity_id)", token).ConfigureAwait(false);
            await context.ExecuteAsync("CREATE INDEX idx_tracked_work_tenant_conversation ON tracked_work(tenant_id, conversation_id)", token).ConfigureAwait(false);
            await context.ExecuteAsync("CREATE INDEX idx_tracked_work_state ON tracked_work(state)", token).ConfigureAwait(false);
            await context.ExecuteAsync("CREATE INDEX idx_tracked_work_entity ON tracked_work(entity_type, entity_id)", token).ConfigureAwait(false);
        }

        #endregion
    }
}
