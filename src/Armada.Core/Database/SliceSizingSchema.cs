namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 153 (R17-5.1, R17-5.2, R17-5.4): the slice cap on pipelines and the voyage's copy of it
    /// (<c>max_architect_slices</c>), and what the size probe measured for each Architect mission
    /// (<c>mission_size_probes</c>, one row per Architect mission), and the size of the instructions each stage was last
    /// launched with (R17-5.6, <c>missions.prompt_chars</c> and <c>prompt_tokens</c>). Every new column is nullable, so a
    /// 1.6.0 database upgrades with no cap set and the probe's recommendation applies to new voyages only.
    /// Defined once for both providers through <see cref="SchemaMigrationDefinition"/> (R17-7.1).
    /// </summary>
    internal static class SliceSizingSchema
    {
        internal const int Version = 153;

        internal const string ProbesTable = "mission_size_probes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the Architect slice cap, the size probe and the stage prompt size")
            .AddColumn("pipelines", new SchemaColumn("max_architect_slices", SchemaColumnTypeEnum.Integer))
            .AddColumn("voyages", new SchemaColumn("max_architect_slices", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("prompt_chars", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("prompt_tokens", SchemaColumnTypeEnum.BigInteger))
            .CreateTable(new SchemaTable(ProbesTable, new[]
            {
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text, nullable: false, length: 256, primaryKey: true),
                new SchemaColumn("size_class", SchemaColumnTypeEnum.Text, nullable: false, length: 64),
                new SchemaColumn("recommended_cap", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("slice_cap", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("cap_source", SchemaColumnTypeEnum.Text, nullable: false, length: 64),
                new SchemaColumn("named_files", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("new_files", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("covered_lines", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("repository_files", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("recent_diff_lines", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("recent_diff_samples", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("evidence", SchemaColumnTypeEnum.Text, length: 4000),
                new SchemaColumn("probe_ms", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("cap_bounces", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
