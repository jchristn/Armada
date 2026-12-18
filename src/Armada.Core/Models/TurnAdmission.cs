namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The dispatcher's answer to a turn that waited to start.
    /// </summary>
    public sealed class TurnAdmission
    {
        /// <summary>True when the turn is Running and holds a slot of its captain.</summary>
        public bool Admitted { get; private init; } = false;

        /// <summary>Why the turn will never start, in one sentence. Empty when it was admitted.</summary>
        public string Refusal { get; private init; } = String.Empty;

        /// <summary>
        /// The turn may run.
        /// </summary>
        /// <returns>The answer.</returns>
        public static TurnAdmission Admit()
        {
            return new TurnAdmission { Admitted = true };
        }

        /// <summary>
        /// The turn will not run. Waiting would not help.
        /// </summary>
        /// <param name="reason">Why, in one sentence.</param>
        /// <returns>The answer.</returns>
        public static TurnAdmission Refuse(string reason)
        {
            return new TurnAdmission { Refusal = reason ?? String.Empty };
        }
    }
}
