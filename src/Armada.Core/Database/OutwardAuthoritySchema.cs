namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 295 (2.0.0, AG-8.18): what a PostOutward item allows after a run has read text from outside, and how many posts an hour.
    /// </summary>
    internal static class OutwardAuthoritySchema
    {
        internal const int Version = 295;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add outward post limits to authority items")
            .AddColumn("employee_authority_items", new SchemaColumn("after_untrusted", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("employee_authority_items", new SchemaColumn("rate_per_hour", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
