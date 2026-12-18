namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 205 (2.0.0, AG-2.14): an objective keeps the lineage it was created in, so work for it is held to the people
    /// who asked for it; the conversations whose auto-approve was on are reported; and open proposals whose tool is gone are
    /// closed. See <see cref="ActInsideLimitsStep"/>.
    /// </summary>
    internal static class ActInsideLimitsSchema
    {
        internal const int Version = 205;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Keep the people behind an objective, and close what auto-approve left")
            .AddColumn("objectives", new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .DataStep(new ActInsideLimitsStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
