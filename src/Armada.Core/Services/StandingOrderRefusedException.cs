namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// A standing order or a wake outcome that is refused for a reason with a code of its own: a schedule outside the bounds,
    /// a cron expression that never fires, a remote employee, or a second outcome for one wake. Maps to 400, or 409 for an outcome, with Data.Code.
    /// </summary>
    public class StandingOrderRefusedException : ArgumentException
    {
        #region Public-Members

        /// <summary>
        /// An interval or a cron schedule outside the floor of 5 minutes and the ceiling of 7 days.
        /// </summary>
        public const string ScheduleOutOfBounds = "ScheduleOutOfBounds";

        /// <summary>
        /// A cron expression that never comes due.
        /// </summary>
        public const string CronNeverFires = "CronNeverFires";

        /// <summary>
        /// A wake that has its outcome, or a call from a run that does not hold the wake.
        /// </summary>
        public const string WakeOutcomeRefused = "WakeOutcomeRefused";

        /// <summary>
        /// A one-time wake whose time is in the past or too far away.
        /// </summary>
        public const string WakeTimeOutOfBounds = "WakeTimeOutOfBounds";

        /// <summary>
        /// An employee that has as many one-time wakes waiting as it may.
        /// </summary>
        public const string WakeLimitReached = "WakeLimitReached";

        /// <summary>
        /// The code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Whether the refusal is about the state of the wake or the employee rather than the request (409 rather than 400).
        /// </summary>
        public bool IsConflict => Code == WakeOutcomeRefused || Code == WakeLimitReached;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">The code.</param>
        /// <param name="message">What a person reads.</param>
        /// <param name="field">The field it is about, or null.</param>
        public StandingOrderRefusedException(string code, string message, string? field = null) : base(message, field)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
        }

        #endregion
    }
}
