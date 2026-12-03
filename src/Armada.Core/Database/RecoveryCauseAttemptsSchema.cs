namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 151 (R17-2.4): one recovery attempt counter per cause on <c>missions</c>, so an Admiral restart, a
    /// model timeout, a process exit and a lost host each spend their own allowance. The columns are nullable and read
    /// as 0; a mission stored earlier starts every cause at 0, and its legacy <c>redispatch_attempts</c> and
    /// <c>stall_recovery_attempts</c> stay as they were for history.
    /// Defined once for both providers through <see cref="SchemaMigrationDefinition"/> (R17-7.1).
    /// </summary>
    internal static class RecoveryCauseAttemptsSchema
    {
        internal const int Version = 151;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Count recovery attempts per cause on missions")
            .AddColumn("missions", new SchemaColumn("model_timeout_recoveries", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("process_exit_recoveries", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("admiral_restart_recoveries", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("host_lost_recoveries", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
