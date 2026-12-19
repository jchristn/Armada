namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 235 (2.0.0, AG-5.12): how each tier and kind of Needs You item reaches a person, and the person's quiet hours.
    /// </summary>
    internal static class DeliveryPreferencesSchema
    {
        internal const int Version = 235;

        internal const string PreferencesTable = "delivery_preferences";

        internal const string QuietHoursTable = "delivery_quiet_hours";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add delivery preferences and quiet hours")
            .CreateTable(new SchemaTable(PreferencesTable, new[]
            {
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mode", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "user_id", "subject_kind", "subject"))
            .CreateTable(new SchemaTable(QuietHoursTable, new[]
            {
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("time_zone", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("start_minute", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("end_minute", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("first_tier_breaks", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
