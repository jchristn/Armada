namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that everything a <see cref="SchemaRemoval"/> drops was moved first (AG-1.4). The closing phase runs the
    /// verification of every entry it is about to drop, in its own transaction, before the first drop. A verification
    /// only reads.
    /// </summary>
    internal interface ISchemaVerification
    {
        /// <summary>
        /// Name of the verification, used in messages.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Compare the moved data with the old tables.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What does not match, one line each; empty when everything does.</returns>
        Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default);
    }
}
