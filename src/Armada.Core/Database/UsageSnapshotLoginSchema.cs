namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 150 (UX2-T19): <c>usage_snapshots.login_id</c>, the runtime login a usage snapshot was captured under
    /// (null for the host default login). A login's usage and lowest-usage routing read only snapshots captured under
    /// that login, so usage never follows a captain to a login it was later bound to. The column is nullable and is not
    /// backfilled: a snapshot stored earlier reads as captured under the host default login, and a bound captain's next
    /// capture (within <c>RuntimeLogins.UsageRefreshMinutes</c>) records its login.
    /// </summary>
    internal static class UsageSnapshotLoginSchema
    {
        internal const int Version = 150;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Record the runtime login each usage snapshot was captured under";
            return new SchemaMigration(Version, description, new string[]
            {
                SchemaColumnSql.AddColumn(provider, "usage_snapshots", "login_id", SchemaColumnSql.Text(provider, 256))
            })
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.ColumnExists(provider, "usage_snapshots", "login_id")
            };
        }
    }
}
