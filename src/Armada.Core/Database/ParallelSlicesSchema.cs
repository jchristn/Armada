namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 154 (R17-5.14): the most slices of one plan that run at once, on pipelines and on the voyage's copy of
    /// it (<c>max_parallel_slices</c>). Both are nullable: an upgraded pipeline uses the server's MaxParallelSlices.
    /// Defined once for both providers through <see cref="SchemaMigrationDefinition"/> (R17-7.1).
    /// </summary>
    internal static class ParallelSlicesSchema
    {
        internal const int Version = 154;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the parallel slice limit to pipelines and voyages")
            .AddColumn("pipelines", new SchemaColumn("max_parallel_slices", SchemaColumnTypeEnum.Integer))
            .AddColumn("voyages", new SchemaColumn("max_parallel_slices", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
