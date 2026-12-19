namespace Armada.Proxy.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Proxy.Settings;

    /// <summary>
    /// Limits the A2A requests of each caller address: how many in a minute, and how many at once. These callers hold no proxy
    /// session, so the address is all the proxy knows of them.
    /// </summary>
    public class A2ACallerLimiter
    {
        private const int _MaxAddresses = 10000;
        private readonly ProxySettings _Settings;
        private readonly Func<DateTime> _UtcNow;
        private readonly object _Lock = new object();
        private readonly Dictionary<string, A2ACallerWindow> _Windows = new Dictionary<string, A2ACallerWindow>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Proxy settings.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public A2ACallerLimiter(ProxySettings settings, Func<DateTime>? utcNow = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Take a place for a request. Each place taken is given back with <see cref="Leave"/>.
        /// </summary>
        /// <param name="address">Caller address.</param>
        /// <param name="retryAfterSeconds">When to ask again, if refused.</param>
        /// <returns>Whether the request may go on.</returns>
        /// <exception cref="ArgumentNullException">Thrown when address is null or empty.</exception>
        public bool TryEnter(string address, out int retryAfterSeconds)
        {
            if (String.IsNullOrEmpty(address)) throw new ArgumentNullException(nameof(address));
            DateTime now = _UtcNow();
            long minute = now.Ticks / TimeSpan.TicksPerMinute;
            lock (_Lock)
            {
                if (_Windows.Count >= _MaxAddresses && !_Windows.ContainsKey(address))
                {
                    foreach (string idle in _Windows.Where(w => w.Value.Open == 0 && w.Value.Minute != minute).Select(w => w.Key).ToList()) _Windows.Remove(idle);
                    if (_Windows.Count >= _MaxAddresses)
                    {
                        retryAfterSeconds = 60 - now.Second;
                        return false;
                    }
                }

                if (!_Windows.TryGetValue(address, out A2ACallerWindow? window)) _Windows[address] = window = new A2ACallerWindow();
                if (window.Minute != minute)
                {
                    window.Minute = minute;
                    window.Requests = 0;
                }

                if (window.Requests >= _Settings.A2ARequestsPerMinute)
                {
                    retryAfterSeconds = 60 - now.Second;
                    return false;
                }

                window.Requests++;
                if (window.Open >= _Settings.A2AOpenRequestsPerCaller)
                {
                    retryAfterSeconds = 5;
                    return false;
                }

                window.Open++;
                retryAfterSeconds = 0;
                return true;
            }
        }

        /// <summary>
        /// Give a place back.
        /// </summary>
        /// <param name="address">Caller address.</param>
        /// <exception cref="ArgumentNullException">Thrown when address is null or empty.</exception>
        public void Leave(string address)
        {
            if (String.IsNullOrEmpty(address)) throw new ArgumentNullException(nameof(address));
            lock (_Lock)
            {
                if (_Windows.TryGetValue(address, out A2ACallerWindow? window) && window.Open > 0) window.Open--;
            }
        }
    }
}
