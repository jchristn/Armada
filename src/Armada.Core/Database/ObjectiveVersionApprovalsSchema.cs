namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 288 (2.0.0, AG-8.11): objective_version_approvals, the versions a person lets the work of one objective write outside a release.
    /// </summary>
    internal static class ObjectiveVersionApprovalsSchema
    {
        internal const int Version = 288;

        internal const string Table = "objective_version_approvals";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add versions approved for an objective")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("version", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("approved_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("approved_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "objective_id", "version"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
