namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 325 (2.1.0): who does the work that a trigger or a standing order dispatches, as an employee, a duty or both.
    /// It is apart from employee_id, the employee that is woken or follows the order. Null in both, as in every row before it,
    /// runs the pipeline as before.
    /// </summary>
    internal static class DispatchWorkerSchema
    {
        internal const int Version = 325;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add who does the work a trigger or a standing order dispatches")
            .AddColumn("triggers", new SchemaColumn("work_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("triggers", new SchemaColumn("work_duty", SchemaColumnTypeEnum.Text))
            .AddColumn(StandingOrdersSchema.OrdersTable, new SchemaColumn("work_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(StandingOrdersSchema.OrdersTable, new SchemaColumn("work_duty", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
