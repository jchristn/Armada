namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 195 (2.0.0, AG-2.24): the auto-approve switches of captains and vessels become command policies and rules.
    /// See <see cref="AutoApproveStep"/>. Deny rules on renamed Armada tools move with them, see <see cref="CommandRuleCarryStep"/>.
    /// </summary>
    internal static class AutoApproveSchema
    {
        internal const int Version = 195;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Turn the auto-approve switches into command policies and rules")
            .DataStep(new AutoApproveStep())
            .DataStep(new CommandRuleCarryStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
