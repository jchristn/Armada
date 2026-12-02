namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What the recovery owner decided for one mission and cause (R17-2.3): the table row, the allowance used and its
    /// limit, and the reason to write when the mission fails, escalates or is held.
    /// </summary>
    public sealed class WorkRecoveryVerdict
    {
        #region Public-Members

        /// <summary>The situation the decision was looked up by.</summary>
        public RecoveryTableKey Key { get; }

        /// <summary>The table row that applied.</summary>
        public RecoveryTableRow Row { get; }

        /// <summary>The action to take.</summary>
        public WorkRecoveryActionEnum Action => Row.Action;

        /// <summary>The cause.</summary>
        public RecoveryCauseEnum Cause => Key.Cause;

        /// <summary>Recoveries already spent on the cause.</summary>
        public int Used { get; }

        /// <summary>The cause's limit.</summary>
        public int Limit { get; }

        /// <summary>The reason for a failure, escalation or hold, naming the cause that ran out; null otherwise.</summary>
        public string? Reason { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="key">Situation.</param>
        /// <param name="row">Row.</param>
        /// <param name="used">Recoveries spent on the cause.</param>
        /// <param name="limit">The cause's limit.</param>
        /// <param name="reason">Reason, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when key or row is null.</exception>
        public WorkRecoveryVerdict(RecoveryTableKey key, RecoveryTableRow row, int used, int limit, string? reason)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Row = row ?? throw new ArgumentNullException(nameof(row));
            Used = used;
            Limit = limit;
            Reason = reason;
        }

        #endregion
    }
}
