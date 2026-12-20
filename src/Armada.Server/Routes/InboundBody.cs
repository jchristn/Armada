namespace Armada.Server.Routes
{
    using System;
    using System.IO;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Inbound;
    using WatsonWebserver.Core;

    /// <summary>
    /// Reads the body of an unauthenticated inbound call (Teams, a trigger delivery) under its limit, also when the sender
    /// left the length out (O-28), and keeps what it read for the request history, which must not read the body again.
    /// </summary>
    internal static class InboundBody
    {
        private static readonly ConditionalWeakTable<HttpRequestBase, BoundedBody> _Read = new ConditionalWeakTable<HttpRequestBase, BoundedBody>();

        /// <summary>
        /// Read the body of a request under a limit. Broken chunk framing reads as an empty body, which the caller refuses.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="maxBytes">The largest body taken.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The body, or the word that it was over the limit.</returns>
        internal static async Task<BoundedBody> ReadAsync(HttpRequestBase request, int maxBytes, CancellationToken token)
        {
            BoundedBody body = await BoundedBodyReader.ReadAsync(request.ContentLength, request.ChunkedTransfer, request.Data ?? Stream.Null, () => request.DataAsBytes, maxBytes, token).ConfigureAwait(false);
            _Read.AddOrUpdate(request, body);
            return body;
        }

        /// <summary>
        /// What <see cref="ReadAsync"/> read of this request, if it read it.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="body">The body read.</param>
        /// <returns>True when the body was read under a limit.</returns>
        internal static bool TryGetRead(HttpRequestBase request, out BoundedBody? body)
        {
            return _Read.TryGetValue(request, out body);
        }
    }
}
