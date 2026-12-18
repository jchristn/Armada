namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// The changes of state a turn may make. Queued leads to Running or to an end, Running leads to an end, and an end
    /// is final. <c>ITurnMethods.TryTransitionAsync</c> refuses every other change.
    /// </summary>
    public static class TurnStateMachine
    {
        /// <summary>
        /// Whether a turn in the state is over.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>True for Finished, Failed, Cancelled and Interrupted.</returns>
        public static bool IsEnd(TurnStateEnum state)
        {
            return state != TurnStateEnum.Queued && state != TurnStateEnum.Running;
        }

        /// <summary>
        /// Whether a turn may change from one state to another.
        /// </summary>
        /// <param name="from">State it is in.</param>
        /// <param name="to">New state.</param>
        /// <returns>True when the change is allowed.</returns>
        public static bool IsAllowed(TurnStateEnum from, TurnStateEnum to)
        {
            if (IsEnd(from)) return false;
            if (from == TurnStateEnum.Queued) return to == TurnStateEnum.Running || (IsEnd(to) && to != TurnStateEnum.Finished);
            return IsEnd(to);
        }
    }
}
