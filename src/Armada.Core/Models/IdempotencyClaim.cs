namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What became of a key a caller presented.
    /// </summary>
    public sealed class IdempotencyClaim
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="outcome">What the caller should do.</param>
        /// <param name="record">The key's record.</param>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public IdempotencyClaim(IdempotencyOutcomeEnum outcome, IdempotencyRecord record)
        {
            Outcome = outcome;
            Record = record ?? throw new ArgumentNullException(nameof(record));
        }

        /// <summary>What the caller should do.</summary>
        public IdempotencyOutcomeEnum Outcome { get; }

        /// <summary>The key's record: this call's for Run, the first call's otherwise.</summary>
        public IdempotencyRecord Record { get; }
    }
}
