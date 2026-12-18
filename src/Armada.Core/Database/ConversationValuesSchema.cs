namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 191 (2.0.0, AG-2.32): the push category of an action proposal says Proposal.
    /// <see cref="ConversationValuesDataStep"/> does the rewrite.
    /// </summary>
    internal static class ConversationValuesSchema
    {
        internal const int Version = 191;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Rewrite the stored push category of action proposals")
            .DataStep(new ConversationValuesDataStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
