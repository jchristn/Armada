namespace Armada.Core.Database
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Application code that runs between two schema steps of a <see cref="SchemaMigrationDefinition"/> (AG-1.4), inside
    /// the migration's transaction, so the migration is recorded only when the step finished. A step:
    /// <list type="bullet">
    /// <item><description>uses SQL over the connection it is given, never the entity methods, which read the newest
    /// schema and would break when a later migration changes it;</description></item>
    /// <item><description>can run again: every insert skips a row that is already there, and it does nothing when the
    /// table it reads from is gone;</description></item>
    /// <item><description>checks its own result and throws <see cref="SchemaVerificationException"/> when the rows do not
    /// match.</description></item>
    /// </list>
    /// </summary>
    internal interface ISchemaDataStep
    {
        /// <summary>
        /// Name of the step, on one line. It is part of the migration's statements and never changes after a release.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Revision of the step's behavior, 1 or more. Raise it when the code changes what it writes before the migration
        /// has shipped; after that the step is fixed with its migration.
        /// </summary>
        int Revision { get; }

        /// <summary>
        /// Run the step.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="SchemaVerificationException">What the step wrote does not match what it read.</exception>
        Task RunAsync(SchemaStepContext context, CancellationToken token = default);
    }
}
