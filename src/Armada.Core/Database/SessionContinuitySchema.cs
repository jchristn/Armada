namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 231 (2.0.0, AG-5.13): run_sessions, the harness session a conversation (and, from AG-5.5, a standing order) last
    /// ran in, and on turns whether the turn resumed it and how long its prompt was, so the saving and the cost can be measured.
    /// </summary>
    internal static class SessionContinuitySchema
    {
        internal const int Version = 231;

        internal const string Table = "run_sessions";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add run sessions and session measurements on turns")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("owner_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("owner_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("runtime", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("session_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("turns", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("last_sequence", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "owner_kind", "owner_id"))
            .AddColumn(TurnsSchema.Table, new SchemaColumn("session_resumed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(TurnsSchema.Table, new SchemaColumn("prompt_chars", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
