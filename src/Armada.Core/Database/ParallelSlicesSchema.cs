namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 154 (R17-5.14): the most slices of one plan that run at once, on pipelines and on the voyage's copy of
    /// it (<c>max_parallel_slices</c>). Both are nullable: an upgraded pipeline uses the server's MaxParallelSlices.
    /// </summary>
    internal static class ParallelSlicesSchema
    {
        internal const int Version = 154;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add the parallel slice limit to pipelines and voyages";
            string integer = SchemaColumnSql.Integer(provider);
            List<string> statements = new List<string>
            {
                SchemaColumnSql.AddColumn(provider, "pipelines", "max_parallel_slices", integer),
                SchemaColumnSql.AddColumn(provider, "voyages", "max_parallel_slices", integer)
            };
            return new SchemaMigration(Version, description, statements.ToArray())
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.ColumnExists(provider, "voyages", "max_parallel_slices")
            };
        }
    }
}
