namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 279 (2.0.0, AG-8.6): the stored list of a workflow profile's inputs is named for what it holds, and each of its
    /// entries is an object instead of an <c>env:</c>, <c>file:</c> or <c>dir:</c> string.
    /// </summary>
    internal static class WorkflowInputsSchema
    {
        internal const int Version = 279;

        internal const string Table = "workflow_profiles";

        internal const string Column = "required_inputs_json";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Name the inputs of a workflow profile and store them as objects")
            .RenameColumn(Table, "required_secrets_json", Column)
            .DataStep(new WorkflowInputsDataStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
