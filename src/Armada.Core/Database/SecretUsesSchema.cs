namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 277 (2.0.0, AG-8.5): secret_uses, one row for each delivery of a secret to a run, with the attribution columns.
    /// </summary>
    internal static class SecretUsesSchema
    {
        internal const int Version = 277;

        internal const string Table = "secret_uses";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add secret uses")
            .CreateTable(new SchemaTable(Table, new List<SchemaColumn>
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("grant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("run_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("run_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("registry_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("delivery_mode", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("variable_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tool_server_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("ended_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }.Concat(AttributionColumns.All.Select(column => new SchemaColumn(column, SchemaColumnTypeEnum.Text))).ToArray()))
            .CreateIndex(new SchemaIndex("idx_secret_uses_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_secret_uses_run", Table, false, "run_id"))
            .CreateIndex(new SchemaIndex("idx_secret_uses_grant", Table, false, "grant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_secret_uses_secret", Table, false, "secret_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
