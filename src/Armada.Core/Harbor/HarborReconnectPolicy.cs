namespace Armada.Core.Harbor
{
    using System;

    /// <summary>
    /// How long a Harbor waits before it dials the Admiral again. A link that dropped or could not be made is retried
    /// after <see cref="DropDelay"/>, because it heals on its own. A refused handshake (wrong protocol version, bad
    /// credential, tenant limit) heals only when a person changes something, so each refusal in a row doubles the wait
    /// from <see cref="FirstRefusalDelay"/> to <see cref="LongestRefusalDelay"/>. The Harbor never stops trying, so it links
    /// within <see cref="LongestRefusalDelay"/> once the cause is gone, and within <see cref="DropDelay"/> when the
    /// Admiral went away in between, as it does when it is updated. Not thread-safe: the link loop owns it.
    /// </summary>
    public class HarborReconnectPolicy
    {
        #region Public-Members

        /// <summary>
        /// Wait after a link dropped or could not be made.
        /// </summary>
        public static readonly TimeSpan DropDelay = TimeSpan.FromSeconds(3);

        /// <summary>
        /// Wait after the first refusal.
        /// </summary>
        public static readonly TimeSpan FirstRefusalDelay = TimeSpan.FromSeconds(10);

        /// <summary>
        /// The longest wait between refusals.
        /// </summary>
        public static readonly TimeSpan LongestRefusalDelay = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Refusals since the last link that was accepted, dropped or failed to connect.
        /// </summary>
        public int ConsecutiveRefusals { get; private set; } = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The wait after a link that dropped or could not be made. Forgets earlier refusals.
        /// </summary>
        /// <returns>The wait.</returns>
        public TimeSpan AfterDrop()
        {
            ConsecutiveRefusals = 0;
            return DropDelay;
        }

        /// <summary>
        /// The wait after a refused handshake.
        /// </summary>
        /// <returns>The wait.</returns>
        public TimeSpan AfterRefusal()
        {
            TimeSpan delay = FirstRefusalDelay;
            for (int i = 0; i < ConsecutiveRefusals && delay < LongestRefusalDelay; i++) delay += delay;
            if (ConsecutiveRefusals < Int32.MaxValue) ConsecutiveRefusals++;
            return delay < LongestRefusalDelay ? delay : LongestRefusalDelay;
        }

        /// <summary>
        /// A wait in words, for example "3 seconds" or "5 minutes".
        /// </summary>
        /// <param name="delay">Wait.</param>
        /// <returns>Text.</returns>
        public static string Describe(TimeSpan delay)
        {
            int seconds = Math.Max(1, (int)Math.Round(delay.TotalSeconds));
            if (seconds < 60 || seconds % 60 != 0) return seconds + (seconds == 1 ? " second" : " seconds");
            return (seconds / 60) + (seconds == 60 ? " minute" : " minutes");
        }

        #endregion
    }
}
