namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Runtime.CompilerServices;
    using System.Security.Cryptography;
    using System.Text;
    using WatsonWebserver.Core;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Knows which requests and dashboard sockets came through the remote-access Proxy, and refuses on them what
    /// <see cref="RelayedRoutePolicy"/> blocks. Whoever replays relayed traffic to this Admiral's own listener (the
    /// dashboard relay, and the WebSocket command dispatcher for a relayed socket) calls <see cref="Mark(HttpRequestMessage)"/>,
    /// which adds a header with a secret made when the Admiral starts. The request pipeline calls <see cref="Admit"/> first:
    /// it removes the header from every request and remembers the ones that carried the secret, so a caller can neither
    /// claim the mark nor read it back, and it never reaches a handler, a log or the request history.
    /// </summary>
    /// <remarks>Thread safety: all members may be called from any thread.</remarks>
    public sealed class RelayedTrafficGuard
    {
        #region Public-Members

        /// <summary>
        /// Name of the header that carries the mark.
        /// </summary>
        public const string HeaderName = "X-Armada-Relay-Mark";

        #endregion

        #region Private-Members

        private static readonly object _Marked = new object();
        private static readonly Dictionary<string, string[]> _CommandRoutes = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "stop_server", new string[] { "POST", "/api/v1/server/stop" } },
            { "restore", new string[] { "POST", "/api/v1/restore" } }
        };

        private readonly string _Secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        private readonly ConditionalWeakTable<HttpContextBase, object> _RelayedRequests = new ConditionalWeakTable<HttpContextBase, object>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Mark a request to this Admiral's own listener as relayed.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        public void Mark(HttpRequestMessage request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            request.Headers.Remove(HeaderName);
            request.Headers.TryAddWithoutValidation(HeaderName, _Secret);
        }

        /// <summary>
        /// Mark a WebSocket to this Admiral's own listener as relayed.
        /// </summary>
        /// <param name="options">Options of the socket, before it connects.</param>
        /// <exception cref="ArgumentNullException">Thrown when the options are null.</exception>
        public void Mark(ClientWebSocketOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            options.SetRequestHeader(HeaderName, _Secret);
        }

        /// <summary>
        /// Take the mark off an incoming request and remember whether it was genuine. Call it once, before anything else
        /// reads the request's headers; a server may reuse context objects, so an unmarked request clears the memory.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <returns>True when the request came through the relay.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public bool Admit(HttpContextBase ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            bool relayed = TakeMark(ctx.Request.Headers);
            _RelayedRequests.Remove(ctx);
            if (relayed) _RelayedRequests.Add(ctx, _Marked);
            return relayed;
        }

        /// <summary>
        /// Whether a request that <see cref="Admit"/> has seen came through the relay.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <returns>True when relayed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public bool IsRelayed(HttpContextBase ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            return _RelayedRequests.TryGetValue(ctx, out object? _);
        }

        /// <summary>
        /// Why a relayed caller may not call a route, or null when it may.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path without its query string.</param>
        /// <returns>The reason, or null.</returns>
        public static string? RefuseRoute(string? method, string? path)
        {
            RelayedRouteDecision decision = RelayedRoutePolicy.Evaluate(method, path);
            return decision.Allowed ? null : decision.Message + " Open the Admiral directly to do this.";
        }

        /// <summary>
        /// Why a WebSocket command that does not go through a route may not run on a relayed socket, or null when it may.
        /// A command that is sent to its route needs no check here: its marked request is refused by the pipeline.
        /// </summary>
        /// <param name="action">Command action.</param>
        /// <returns>The reason, or null.</returns>
        public static string? RefuseCommand(string? action)
        {
            if (String.IsNullOrWhiteSpace(action) || !_CommandRoutes.TryGetValue(action.Trim(), out string[]? route)) return null;
            return RefuseRoute(route[0], route[1]);
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Remove the mark header from a request's headers and say whether it carried the secret.
        /// </summary>
        internal bool TakeMark(NameValueCollection? headers)
        {
            string[]? values = headers?.GetValues(HeaderName);
            if (headers == null || values == null) return false;
            headers.Remove(HeaderName);

            byte[] expected = Encoding.ASCII.GetBytes(_Secret);
            bool relayed = false;
            foreach (string value in values)
            {
                foreach (string part in (value ?? String.Empty).Split(','))
                {
                    if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(part.Trim()), expected)) relayed = true;
                }
            }

            return relayed;
        }

        #endregion
    }
}
