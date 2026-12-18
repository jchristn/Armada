namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The data step of migration 191 (AG-2.32). A second run changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class ConversationValuesDataStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name { get; } = "rewrite the push category of action proposals";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            await context.ExecuteAsync("UPDATE push_devices SET categories = REPLACE(categories, 'AskProposal', 'Proposal') WHERE categories LIKE '%AskProposal%';", token).ConfigureAwait(false);
        }
    }
}
