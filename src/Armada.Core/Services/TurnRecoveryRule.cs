namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What startup does with a turn it finds in one state. No rule runs a turn again: a turn may have acted on the world
    /// before it was cut off, and running it twice would act twice.
    /// </summary>
    public sealed class TurnRecoveryRule
    {
        /// <summary>State the turn was found in.</summary>
        public TurnStateEnum State { get; init; } = TurnStateEnum.Queued;

        /// <summary>State it is moved to, or null to leave it.</summary>
        public TurnStateEnum? MoveTo { get; init; } = null;

        /// <summary>Whether the employee's next turn is told what this one had done.</summary>
        public bool TellNextTurn { get; init; } = false;

        /// <summary>What the person reads where the reply would have been.</summary>
        public string Explanation { get; init; } = String.Empty;
    }
}
