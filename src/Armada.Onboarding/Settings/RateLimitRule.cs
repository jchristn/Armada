namespace Armada.Onboarding.Settings
{
    using System;

    /// <summary>
    /// One sliding-window rate limit: at most <see cref="MaxRequests"/> requests per key in <see cref="WindowSeconds"/>.
    /// </summary>
    public class RateLimitRule
    {
        /// <summary>
        /// Requests allowed per key and window. Default 10, minimum 1, maximum 100000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 100000.</exception>
        public int MaxRequests
        {
            get { return _MaxRequests; }
            set
            {
                if (value < 1 || value > 100000) throw new ArgumentOutOfRangeException(nameof(MaxRequests), "MaxRequests must be 1 to 100000.");
                _MaxRequests = value;
            }
        }

        /// <summary>
        /// Window length in seconds. Default 900, minimum 1, maximum 86400.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 86400.</exception>
        public int WindowSeconds
        {
            get { return _WindowSeconds; }
            set
            {
                if (value < 1 || value > 86400) throw new ArgumentOutOfRangeException(nameof(WindowSeconds), "WindowSeconds must be 1 to 86400.");
                _WindowSeconds = value;
            }
        }

        private int _MaxRequests = 10;
        private int _WindowSeconds = 900;

        /// <summary>
        /// Instantiate with the defaults (10 requests per 15 minutes).
        /// </summary>
        public RateLimitRule()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="maxRequests">Requests allowed per window.</param>
        /// <param name="windowSeconds">Window length in seconds.</param>
        public RateLimitRule(int maxRequests, int windowSeconds)
        {
            MaxRequests = maxRequests;
            WindowSeconds = windowSeconds;
        }
    }
}
