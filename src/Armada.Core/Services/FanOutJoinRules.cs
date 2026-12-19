namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How a fan-out joins (AG-6.14): how many of its assignments must complete, and whether it is met, can no longer be met, or
    /// waits. All, Any and Quorum differ only in the number required.
    /// </summary>
    public static class FanOutJoinRules
    {
        /// <summary>
        /// Time limit of a fan-out that names none, in minutes: a day.
        /// </summary>
        public const int DefaultTimeLimitMinutes = 1440;

        /// <summary>
        /// Longest time limit, in minutes: seven days, the default age of a lineage.
        /// </summary>
        public const int MaxTimeLimitMinutes = 10080;

        /// <summary>
        /// Assignments that must complete.
        /// </summary>
        /// <param name="join">Join policy.</param>
        /// <param name="quorum">Quorum, for a Quorum join.</param>
        /// <param name="branches">Assignments made.</param>
        /// <returns>The number required.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when branches is below one, or a quorum is missing or outside 1 to branches.</exception>
        public static int Required(JoinPolicyEnum join, int? quorum, int branches)
        {
            if (branches < 1) throw new ArgumentOutOfRangeException(nameof(branches));
            switch (join)
            {
                case JoinPolicyEnum.All: return branches;
                case JoinPolicyEnum.Any: return 1;
                default:
                    if (!quorum.HasValue || quorum.Value < 1 || quorum.Value > branches) throw new ArgumentOutOfRangeException(nameof(quorum));
                    return quorum.Value;
            }
        }

        /// <summary>
        /// Where a fan-out stands, from its branches.
        /// </summary>
        /// <param name="required">Assignments that must complete.</param>
        /// <param name="completed">Branches that completed.</param>
        /// <param name="open">Branches that have not ended.</param>
        /// <returns>Met when enough completed, Failed when too few can still complete, otherwise Open.</returns>
        public static FanOutStateEnum Decide(int required, int completed, int open)
        {
            if (completed >= required) return FanOutStateEnum.Met;
            if (completed + open < required) return FanOutStateEnum.Failed;
            return FanOutStateEnum.Open;
        }
    }
}
