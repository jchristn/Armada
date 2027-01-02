namespace Armada.Core.Services
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// A stop of one Harbor job between its request and the job's exit: who waits for the exit, and whether the intent stands.
    /// Guarded by the lock of the <see cref="HarborConnectionManager"/> that owns it.
    /// </summary>
    internal sealed class HarborPendingStop
    {
        #region Public-Members

        /// <summary>
        /// Completes when the job's exit was handled.
        /// </summary>
        public TaskCompletionSource<bool> Confirmed { get; } = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Callers that wait for the exit now.
        /// </summary>
        public int Waiters { get; set; } = 0;

        /// <summary>
        /// Whether the intent to stop the job was noted. It stands until the exit or until the stop is withdrawn.
        /// </summary>
        public bool IntentNoted { get; set; } = false;

        /// <summary>
        /// Whether the Harbor may have received a stop request.
        /// </summary>
        public bool Sent { get; set; } = false;

        /// <summary>
        /// When the last request was sent (UTC), or null when it was not sent in this life of the Admiral.
        /// </summary>
        public DateTime? SentUtc { get; set; } = null;

        /// <summary>
        /// The link the last request was sent over, or null when it was not sent in this life of the Admiral.
        /// </summary>
        public HarborConnection? SentOver { get; set; } = null;

        /// <summary>
        /// Whether the job's exit arrived, also when it could not be stored yet. A stop that was sent then stands.
        /// </summary>
        public bool ExitArrived { get; set; } = false;

        /// <summary>
        /// Whether the exit arrived while a caller waited for it, so that caller decides what follows.
        /// </summary>
        public bool ExitClaimed { get; set; } = false;

        /// <summary>
        /// Completes when the withdrawal that runs now has ended, or null when none runs. A new stop waits for it.
        /// </summary>
        public TaskCompletionSource<bool>? Withdrawal { get; set; } = null;

        #endregion
    }
}
