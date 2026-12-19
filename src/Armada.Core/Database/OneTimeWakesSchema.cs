namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 312 (2.0.0, AG-16.11): what a one-time wake remembers of the moment it was asked for, and the index that
    /// finds the next one of an employee. The wake itself is a row of wakes, in the state Waiting until it is due.
    /// </summary>
    internal static class OneTimeWakesSchema
    {
        internal const int Version = 312;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add one-time wakes")
            .AddColumn(WakesSchema.WakesTable, new SchemaColumn("asked_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(WakesSchema.WakesTable, new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text))
            .AddColumn(WakesSchema.WakesTable, new SchemaColumn("asked_mission_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_wakes_employee_state_due", WakesSchema.WakesTable, false, "employee_id", "state", "due_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
