namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 250 (2.0.0, AG-6.13): what an employee declares about its work beyond its duty: a JSON Schema for its
    /// input, one for its result, and the output checks that need no repository.
    /// </summary>
    internal static class EmployeeContractsSchema
    {
        internal const int Version = 250;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add input and result schemas and output checks to employees")
            .AddColumn("employees", new SchemaColumn("input_schema", SchemaColumnTypeEnum.Text))
            .AddColumn("employees", new SchemaColumn("result_schema", SchemaColumnTypeEnum.Text))
            .AddColumn("employees", new SchemaColumn("output_checks", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
