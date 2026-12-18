namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 219 (2.0.0, AG-3.11): lines between two subtrees, so that their employees may contact each other.
    /// </summary>
    internal static class TeamConnectionsSchema
    {
        internal const int Version = 219;

        internal const string Table = "team_connections";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add team connections")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("first_employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("second_employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_team_connections_pair", Table, true, "tenant_id", "first_employee_id", "second_employee_id"))
            .CreateIndex(new SchemaIndex("idx_team_connections_second", Table, false, "second_employee_id"))
            .CreateIndex(new SchemaIndex("idx_team_connections_tenant", Table, false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
