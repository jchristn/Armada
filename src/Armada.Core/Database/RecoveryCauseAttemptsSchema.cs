namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 151 (R17-2.4): one recovery attempt counter per cause on <c>missions</c>, so an Admiral restart, a
    /// model timeout, a process exit and a lost host each spend their own allowance. The columns are nullable and read
    /// as 0; a mission stored earlier starts every cause at 0, and its legacy <c>redispatch_attempts</c> and
    /// <c>stall_recovery_attempts</c> stay as they were for history.
    /// </summary>
    internal static class RecoveryCauseAttemptsSchema
    {
        internal const int Version = 151;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Count recovery attempts per cause on missions";
            string integer = SchemaColumnSql.Integer(provider);
            return new SchemaMigration(Version, description, new string[]
            {
                SchemaColumnSql.AddColumn(provider, "missions", "model_timeout_recoveries", integer),
                SchemaColumnSql.AddColumn(provider, "missions", "process_exit_recoveries", integer),
                SchemaColumnSql.AddColumn(provider, "missions", "admiral_restart_recoveries", integer),
                SchemaColumnSql.AddColumn(provider, "missions", "host_lost_recoveries", integer)
            })
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.ColumnExists(provider, "missions", "host_lost_recoveries")
            };
        }
    }
}
