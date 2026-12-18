namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 232 (2.0.0, AG-5.3): the urgency, expiry, scheduled redelivery, subject and forwarding of an item in an
    /// employee's inbox.
    /// </summary>
    internal static class EmployeeInboxKindsSchema
    {
        internal const int Version = 232;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add urgency, expiry and redelivery to employee inbox items")
            .AddColumn(EmployeeInboxSchema.ItemsTable, new SchemaColumn("urgency", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Normal'"))
            .AddColumn(EmployeeInboxSchema.ItemsTable, new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(EmployeeInboxSchema.ItemsTable, new SchemaColumn("redeliver_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(EmployeeInboxSchema.ItemsTable, new SchemaColumn("subject_id", SchemaColumnTypeEnum.Text))
            .AddColumn(EmployeeInboxSchema.ItemsTable, new SchemaColumn("forwarded_from_employee_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_redeliver", EmployeeInboxSchema.ItemsTable, false, "state", "redeliver_utc"))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_expires", EmployeeInboxSchema.ItemsTable, false, "state", "expires_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
