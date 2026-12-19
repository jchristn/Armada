namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 273 (2.0.0, AG-8.23): what a workflow profile needs is stored as structured references. The legacy
    /// <c>env:</c>, <c>file:</c> and <c>dir:</c> strings and bare names are converted.
    /// </summary>
    internal static class WorkflowInputsSchema
    {
        internal const int Version = 273;

        internal const string Table = "workflow_profiles";

        internal const string LegacyColumn = "required_secrets_json";

        internal const string Column = "required_inputs_json";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Store the inputs of a workflow profile as references")
            .AddColumn(Table, new SchemaColumn(Column, SchemaColumnTypeEnum.Text))
            .DataStep(new WorkflowInputsStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
