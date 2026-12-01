namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One recorded dock provisioning failure of a mission: its cause, and how many consecutive failures in a row had
    /// that same cause.
    /// </summary>
    internal sealed class ProvisionFailureRecord
    {
        /// <summary>Consecutive failures with this cause, this one included.</summary>
        internal int ConsecutiveIdentical { get; }

        /// <summary>Operator-facing reason.</summary>
        internal string Reason { get; }

        /// <summary>Provisioning step that failed.</summary>
        internal BlackBoxStepEnum Step { get; }

        /// <summary>The exception, when one was thrown.</summary>
        internal Exception? Cause { get; }

        /// <summary>The dock service's failure details, when it recorded them.</summary>
        internal DockProvisionFailure? Failure { get; }

        internal ProvisionFailureRecord(int consecutiveIdentical, string reason, BlackBoxStepEnum step, Exception? cause, DockProvisionFailure? failure)
        {
            Failure = failure;
            ConsecutiveIdentical = consecutiveIdentical;
            Reason = reason ?? throw new ArgumentNullException(nameof(reason));
            Step = step;
            Cause = cause;
        }
    }
}
