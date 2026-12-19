namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// The rules of a finding's states (AG-7.1, AG-7.2): who may move it from where, and what each step makes of it. Every
    /// change of a finding goes through <see cref="FindingService"/>, which asks here.
    /// </summary>
    public static class FindingStates
    {
        /// <summary>
        /// Whether the addressee still owes an answer.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>True for Open and Reopened.</returns>
        public static bool AwaitsAnswer(FindingStateEnum state)
        {
            return state == FindingStateEnum.Open || state == FindingStateEnum.Reopened;
        }

        /// <summary>
        /// The state after the addressee answered. A non-blocking finding is deferred, or marked a duplicate, by its addressee
        /// alone. Every other answer waits for the author.
        /// </summary>
        /// <param name="severity">Severity.</param>
        /// <param name="disposition">The answer.</param>
        /// <returns>Closed or Answered.</returns>
        public static FindingStateEnum AfterAnswer(HandoffFindingSeverityEnum severity, FindingDispositionEnum disposition)
        {
            bool alone = severity != HandoffFindingSeverityEnum.Blocking && (disposition == FindingDispositionEnum.Deferred || disposition == FindingDispositionEnum.Duplicate);
            return alone ? FindingStateEnum.Closed : FindingStateEnum.Answered;
        }

        /// <summary>
        /// The state after the author did not agree with the answer. A rejection or a deferral the author objects to is a
        /// dispute. Anything else goes back to the addressee.
        /// </summary>
        /// <param name="disposition">The answer.</param>
        /// <returns>Disputed or Reopened.</returns>
        public static FindingStateEnum AfterObjection(FindingDispositionEnum? disposition)
        {
            return disposition == FindingDispositionEnum.Rejected || disposition == FindingDispositionEnum.Deferred ? FindingStateEnum.Disputed : FindingStateEnum.Reopened;
        }

        /// <summary>
        /// Whether the finding was right, as far as the answer tells. It was when its addressee fixed or deferred it.
        /// </summary>
        /// <param name="disposition">The answer.</param>
        /// <returns>True, or null when the answer does not tell.</returns>
        public static bool? UpheldBy(FindingDispositionEnum disposition)
        {
            return disposition == FindingDispositionEnum.Fixed || disposition == FindingDispositionEnum.Deferred ? true : null;
        }

        /// <summary>
        /// Whether a step may move a finding from one state to another.
        /// </summary>
        /// <param name="from">State before.</param>
        /// <param name="act">The step.</param>
        /// <param name="to">State after.</param>
        /// <returns>True when it may.</returns>
        public static bool IsValid(FindingStateEnum from, FindingActEnum act, FindingStateEnum to)
        {
            switch (act)
            {
                case FindingActEnum.Disposed:
                    return AwaitsAnswer(from) && (to == FindingStateEnum.Answered || to == FindingStateEnum.Closed);
                case FindingActEnum.Verified:
                    return from == FindingStateEnum.Answered && to == FindingStateEnum.Closed;
                case FindingActEnum.Reopened:
                    return from == FindingStateEnum.Answered && (to == FindingStateEnum.Reopened || to == FindingStateEnum.Disputed);
                case FindingActEnum.Decided:
                    return from == FindingStateEnum.Disputed && (to == FindingStateEnum.Reopened || to == FindingStateEnum.Closed);
                case FindingActEnum.Escalated:
                    return AwaitsAnswer(from) && to == FindingStateEnum.Disputed;
                case FindingActEnum.AmendmentStarted:
                case FindingActEnum.AmendmentRefused:
                    return AwaitsAnswer(from) && to == from;
                default:
                    return false;
            }
        }
    }
}
