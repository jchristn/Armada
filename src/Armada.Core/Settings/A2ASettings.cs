namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Services;

    /// <summary>
    /// The Admiral's A2A server (AG-4.4). It is on by default, and nothing is reachable through it until a person raises an
    /// employee's exposure.
    /// </summary>
    public class A2ASettings
    {
        #region Public-Members

        /// <summary>
        /// The JSON-RPC binding's name.
        /// </summary>
        public const string JsonRpcBinding = "JSONRPC";

        /// <summary>
        /// The HTTP+JSON binding's name.
        /// </summary>
        public const string HttpJsonBinding = "HTTP+JSON";

        /// <summary>
        /// Smallest request body limit, 64 KiB.
        /// </summary>
        public const int SmallestMessageBytes = 64 * 1024;

        /// <summary>
        /// Largest request body limit, 8 MiB: what the proxy relays.
        /// </summary>
        public const int LargestMessageBytes = 8 * 1024 * 1024;

        /// <summary>
        /// Whether the Admiral serves /a2a. Default true.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The address outside callers reach the Admiral at, which Agent Cards name, for example https://agents.example.com.
        /// Null (default) uses the Admiral's own address.
        /// </summary>
        public string? PublicBaseUrl
        {
            get => _PublicBaseUrl;
            set
            {
                if (String.IsNullOrWhiteSpace(value))
                {
                    _PublicBaseUrl = null;
                    return;
                }

                string text = value.Trim().TrimEnd('/');
                if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || !String.IsNullOrEmpty(uri.Query))
                    throw new ArgumentException("a2a.publicBaseUrl must be an absolute http or https URL without a query.", nameof(PublicBaseUrl));
                _PublicBaseUrl = text;
            }
        }

        /// <summary>
        /// The bindings served: JSONRPC and HTTP+JSON (both by default). gRPC is not offered (the Voltaic.A2A audit found no use).
        /// </summary>
        [CollectionBound(2, Reason = "The setter takes the two names served and drops duplicates")]
        public List<string> Bindings
        {
            get => _Bindings;
            set
            {
                List<string> chosen = (value ?? new List<string>()).Select(b => (b ?? "").Trim().ToUpperInvariant()).Where(b => b.Length > 0).Distinct(StringComparer.Ordinal).ToList();
                foreach (string binding in chosen)
                {
                    if (binding != JsonRpcBinding && binding != HttpJsonBinding)
                        throw new ArgumentException("a2a.bindings holds JSONRPC and HTTP+JSON only: " + binding, nameof(Bindings));
                }

                _Bindings = chosen.Count == 0 ? new List<string> { JsonRpcBinding, HttpJsonBinding } : chosen;
            }
        }

        /// <summary>
        /// The largest request body, in bytes: 4 MiB by default, between 64 KiB and 8 MiB.
        /// </summary>
        public int MaxMessageBytes
        {
            get => _MaxMessageBytes;
            set
            {
                if (value < SmallestMessageBytes || value > LargestMessageBytes) throw new ArgumentOutOfRangeException(nameof(MaxMessageBytes), "a2a.maxMessageBytes is between 65536 and 8388608.");
                _MaxMessageBytes = value;
            }
        }

        /// <summary>
        /// How long a rotated card signing key is still published, in days. Default 7, between 1 and 90.
        /// </summary>
        public int PreviousKeyDays
        {
            get => _PreviousKeyDays;
            set
            {
                if (value < 1 || value > 90) throw new ArgumentOutOfRangeException(nameof(PreviousKeyDays), "a2a.previousKeyDays is between 1 and 90.");
                _PreviousKeyDays = value;
            }
        }

        #endregion

        #region Private-Members

        private string? _PublicBaseUrl = null;
        private List<string> _Bindings = new List<string> { JsonRpcBinding, HttpJsonBinding };
        private int _MaxMessageBytes = 4 * 1024 * 1024;
        private int _PreviousKeyDays = 7;

        #endregion
    }
}
