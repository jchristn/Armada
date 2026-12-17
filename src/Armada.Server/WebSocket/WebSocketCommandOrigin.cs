namespace Armada.Server.WebSocket
{
    using System;
    using System.Runtime.CompilerServices;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading.Tasks;
    using WatsonWebserver.Core;

    /// <summary>
    /// Marks the requests the WebSocket dispatcher sends to the Admiral's own listener, and gives them the address of the
    /// socket's client in place of loopback, so rate limits, request history and the routes that answer only this computer
    /// see the real caller. The mark carries a secret made at startup: a client that sends the header itself is served as if
    /// it had not.
    /// </summary>
    public sealed class WebSocketCommandOrigin
    {
        #region Public-Members

        /// <summary>
        /// Internal request header: the secret and the client address. It never leaves the process and is taken off every
        /// request that arrives.
        /// </summary>
        public const string HeaderName = "X-Armada-Socket-Command";

        #endregion

        #region Private-Members

        private readonly string _Secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        private readonly ConditionalWeakTable<HttpContextBase, object> _Dispatched = new ConditionalWeakTable<HttpContextBase, object>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The header value for a command of a client.
        /// </summary>
        /// <param name="clientAddress">Address of the socket's client.</param>
        /// <returns>Header value.</returns>
        public string ValueFor(string clientAddress)
        {
            return _Secret + ";" + (clientAddress ?? String.Empty);
        }

        /// <summary>
        /// Read and remove the mark of an arriving request. Call it first for every request.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <returns>True when the dispatcher of this process sent the request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ctx"/> is null.</exception>
        public bool Accept(HttpContextBase ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            // Watson may reuse context objects across requests.
            _Dispatched.Remove(ctx);
            string? value = ctx.Request.Headers.Get(HeaderName);
            if (value == null) return false;
            ctx.Request.Headers.Remove(HeaderName);

            int separator = value.IndexOf(';');
            if (separator < 0) return false;
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(value.Substring(0, separator)), Encoding.UTF8.GetBytes(_Secret))) return false;

            string address = value.Substring(separator + 1);
            if (address.Length > 0) ctx.Request.Source.IpAddress = address;
            _Dispatched.Add(ctx, this);
            return true;
        }

        /// <summary>
        /// Middleware: routes of dispatched requests write their replies in the socket's JSON form.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <param name="next">The rest of the pipeline.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task ReplyFormatMiddlewareAsync(HttpContextBase ctx, Func<Task> next)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (next == null) throw new ArgumentNullException(nameof(next));
            WebSocketJson.ServesCommand = _Dispatched.TryGetValue(ctx, out _);
            try
            {
                await next().ConfigureAwait(false);
            }
            finally
            {
                WebSocketJson.ServesCommand = false;
            }
        }

        #endregion
    }
}
