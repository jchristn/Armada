namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Data that a schema upgrade moved does not match the tables it came from (AG-1.4, AG-1.6). The transaction is rolled
    /// back and nothing is dropped: fix the cause and start again, or restore the backup.
    /// </summary>
    public class SchemaVerificationException : InvalidOperationException
    {
        /// <summary>
        /// Name of the data step or verification that failed.
        /// </summary>
        public string Verification { get; }

        /// <summary>
        /// What does not match, one line each.
        /// </summary>
        public IReadOnlyList<string> Mismatches { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="verification">Name of the data step or verification.</param>
        /// <param name="mismatches">What does not match.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public SchemaVerificationException(string verification, IEnumerable<string> mismatches)
            : this(verification, (mismatches ?? throw new ArgumentNullException(nameof(mismatches))).ToArray())
        {
        }

        private SchemaVerificationException(string verification, string[] mismatches)
            : base("The database upgrade stopped because moved data does not match its source (" + verification + "): "
                + string.Join("; ", mismatches) + ". No old table or column was dropped. Fix the cause and start Armada again, or restore the backup. See docs/UPGRADING.md.")
        {
            Verification = string.IsNullOrEmpty(verification) ? throw new ArgumentNullException(nameof(verification)) : verification;
            Mismatches = mismatches;
        }
    }
}
