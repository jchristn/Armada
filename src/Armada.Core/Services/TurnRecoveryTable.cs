namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// What the Admiral does at startup with every turn the last process left behind, one row per state. The counterpart
    /// of <see cref="RecoveryDecisionTable"/> for turns: simpler, because a turn is never relaunched.
    /// </summary>
    public static class TurnRecoveryTable
    {
        /// <summary>
        /// What a conversation is told when the turn that was cut off is written again, which happens to a turn that nobody's
        /// message started.
        /// </summary>
        public const string RetriedExplanation = "Armada restarted while this was being written. It is written again.";

        /// <summary>
        /// The rows, one for each <see cref="TurnStateEnum"/>.
        /// </summary>
        public static IReadOnlyList<TurnRecoveryRule> Rules { get; } = new List<TurnRecoveryRule>
        {
            new TurnRecoveryRule
            {
                State = TurnStateEnum.Queued,
                MoveTo = TurnStateEnum.Interrupted,
                Explanation = "Armada restarted before this was answered. Nothing was done. The next turn answers it."
            },
            new TurnRecoveryRule
            {
                State = TurnStateEnum.Running,
                MoveTo = TurnStateEnum.Interrupted,
                TellNextTurn = true,
                Explanation = "Armada restarted while this was being answered. Anything already done stays done, and the next answer takes it into account. Send the message again to continue."
            },
            new TurnRecoveryRule { State = TurnStateEnum.Finished },
            new TurnRecoveryRule { State = TurnStateEnum.Failed },
            new TurnRecoveryRule { State = TurnStateEnum.Cancelled },
            // Interrupted by an earlier restart: the turn after it may not have run yet, so it is still to be told.
            new TurnRecoveryRule { State = TurnStateEnum.Interrupted, TellNextTurn = true }
        }.AsReadOnly();

        /// <summary>
        /// The row of a state.
        /// </summary>
        /// <param name="state">State the turn was found in.</param>
        /// <returns>The row.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the state has no row.</exception>
        public static TurnRecoveryRule For(TurnStateEnum state)
        {
            return Rules.FirstOrDefault(rule => rule.State == state)
                ?? throw new ArgumentOutOfRangeException(nameof(state), state, "The state has no row in TurnRecoveryTable.");
        }
    }
}
