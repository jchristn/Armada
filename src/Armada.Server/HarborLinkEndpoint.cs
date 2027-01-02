namespace Armada.Server
{
    using System;
    using System.Net.WebSockets;
    using System.Threading;
    using System.Threading.Tasks;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.WebSockets;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The server-side Harbor link endpoint. Accepts the client-to-server WebSocket a Harbor dials, reads
    /// its handshake, registers it with the connection manager, acknowledges with the advertised MCP URL,
    /// and then feeds every subsequent message to the manager until the link closes.
    /// </summary>
    public class HarborLinkEndpoint
    {
        #region Private-Members

        private const int HandshakeTimeoutMs = 15000;
        private const int UnknownHandshakeTimeoutMs = 2000;
        private const int CloseTimeoutMs = 2000;
        private const int CredentialCheckMs = 30000;
        private readonly string _Header = "[HarborLink] ";
        private readonly HarborConnectionManager _Manager;
        private readonly HarborServerSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly Func<string?, string?, Task<AuthContext>>? _Authenticate;
        private readonly bool _ListenerIsLoopback;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="manager">Harbor connection manager.</param>
        /// <param name="settings">Harbor server settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="authenticate">Credential validator (Authorization header, X-Token), as for REST.</param>
        /// <param name="listenerIsLoopback">Whether the Admiral's listener is bound to a loopback hostname.</param>
        public HarborLinkEndpoint(
            HarborConnectionManager manager,
            HarborServerSettings settings,
            LoggingModule logging,
            Func<string?, string?, Task<AuthContext>>? authenticate = null,
            bool listenerIsLoopback = true)
        {
            _Manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Authenticate = authenticate;
            _ListenerIsLoopback = listenerIsLoopback;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Watson WebSocket handler for the Harbor link. Registered on the main server at the configured
        /// link path.
        /// </summary>
        /// <param name="ctx">HTTP context of the upgrade.</param>
        /// <param name="session">WebSocket session.</param>
        public async Task HandleWebSocketAsync(HttpContextBase ctx, WebSocketSession session)
        {
            _Logging.Info(_Header + "link opened from " + session.RemoteIp + ":" + session.RemotePort);
            string? harborId = null;
            HarborSendDelegate? link = null;

            // Cancelled when the connection manager finds this link dead (no message for about three heartbeat
            // intervals), so a half-open socket stops being read and the Harbor's next dial replaces it.
            using CancellationTokenSource linkCts = CancellationTokenSource.CreateLinkedTokenSource(ctx.Token);
            using CancellationTokenSource handshakeCts = new CancellationTokenSource();
            using CancellationTokenSource checkCts = new CancellationTokenSource();
            Task unannounced = Task.CompletedTask;
            Task checking = Task.CompletedTask;
            Action closeLink = () =>
            {
                try { linkCts.Cancel(); }
                catch (ObjectDisposedException) { }
            };

            try
            {
                // A Harbor sends its handshake at once and gets its answer then. Nothing a silent peer sends later can make a
                // link without a credential acceptable, so it is refused without a handshake.
                string? refused = HasCredential(ctx) ? null : RefuseWithoutCredential(session.RemoteIp);
                if (refused != null) unannounced = RefuseSilentAsync(session, refused, handshakeCts.Token, closeLink);
                else linkCts.CancelAfter(HandshakeTimeoutMs);

                await foreach (WebSocketMessage message in session.ReadMessagesAsync(linkCts.Token))
                {
                    if (message.MessageType != WebSocketMessageType.Text || String.IsNullOrEmpty(message.Text)) continue;

                    HarborMessage parsed;
                    try
                    {
                        parsed = HarborProtocol.Deserialize(message.Text);
                    }
                    catch (FormatException e)
                    {
                        _Logging.Warn(_Header + "dropping malformed message: " + e.ToString());
                        continue;
                    }

                    if (harborId == null)
                    {
                        handshakeCts.Cancel();
                        if (parsed is not HarborHandshake handshake)
                        {
                            await SendAsync(session, new HarborError { Message = "The first message on a Harbor link must be a handshake." }).ConfigureAwait(false);
                            break;
                        }

                        // The version comes first: a 1.x Harbor holds a key that 2.0 does not accept, and a new key would
                        // not help it.
                        string? oldVersion = HarborProtocolVersion.RefuseHarbor(handshake.ProtocolVersion);
                        HarborLinkIdentity identity = oldVersion != null
                            ? HarborLinkIdentity.Deny(oldVersion)
                            : await AuthorizeAsync(ctx, session.RemoteIp, handshake.HarborId).ConfigureAwait(false);
                        if (identity.DenyReason != null)
                        {
                            _Logging.Warn(_Header + "refused link from " + session.RemoteIp + ": " + identity.DenyReason);
                            await RefuseAsync(session, handshake.CorrelationId, identity.DenyReason).ConfigureAwait(false);
                            break;
                        }

                        HarborSendDelegate send = (outbound, token) => SendAsync(session, outbound);
                        link = send;
                        HarborHandshakeAck ack = await _Manager.OnHandshakeAsync(handshake, identity.TenantId, identity.UserId, send, ctx.Token, closeLink).ConfigureAwait(false);
                        await SendAsync(session, ack).ConfigureAwait(false);

                        // Only an accepted link owns the id: a refused link must not mark the registered Harbor
                        // disconnected when it closes.
                        if (!ack.Accepted) break;
                        harborId = handshake.HarborId;
                        linkCts.CancelAfter(Timeout.Infinite);
                        if (HasCredential(ctx)) checking = KeepCheckingAsync(ctx, session.RemoteIp, harborId, checkCts.Token, closeLink);
                        continue;
                    }

                    await _Manager.OnMessageAsync(harborId, parsed, ctx.Token, link).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Server shutting down, link closed, or the link was found dead.
                if (linkCts.IsCancellationRequested && !ctx.Token.IsCancellationRequested)
                    _Logging.Warn(_Header + (harborId != null ? "closing dead link of harbor " + harborId : "closing a link that sent no handshake") + " from " + session.RemoteIp + ":" + session.RemotePort);
            }
            catch (Exception e)
            {
                _Logging.Warn(_Header + "link error: " + e.ToString());
            }
            finally
            {
                handshakeCts.Cancel();
                checkCts.Cancel();
                await unannounced.ConfigureAwait(false);
                await checking.ConfigureAwait(false);

                // Pass this socket's link so a close that arrives after the Harbor already reconnected on a new socket
                // does not tear down the new connection.
                if (harborId != null)
                    await _Manager.OnDisconnectedAsync(harborId, link, CancellationToken.None).ConfigureAwait(false);
                _Logging.Info(_Header + "link closed from " + session.RemoteIp + ":" + session.RemotePort);
            }
        }

        #endregion

        #region Private-Methods

        private static Task SendAsync(WebSocketSession session, HarborMessage message)
        {
            return session.SendTextAsync(HarborProtocol.Serialize(message));
        }

        private async Task RefuseSilentAsync(WebSocketSession session, string reason, CancellationToken handshakeSeen, Action closeLink)
        {
            try
            {
                await Task.Delay(UnknownHandshakeTimeoutMs, handshakeSeen).ConfigureAwait(false);
                _Logging.Warn(_Header + "refused link from " + session.RemoteIp + ": " + reason);
                await RefuseAsync(session, null, reason).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                _Logging.Warn(_Header + "could not refuse a link: " + e.ToString());
            }

            closeLink();
        }

        // A credential that was revoked, expired or disabled ends the link it opened. The Harbor dials again and is told why.
        private async Task KeepCheckingAsync(HttpContextBase ctx, string? remoteIp, string harborId, CancellationToken token, Action closeLink)
        {
            while (true)
            {
                try
                {
                    await Task.Delay(CredentialCheckMs, token).ConfigureAwait(false);
                    HarborLinkIdentity identity = await AuthorizeAsync(ctx, remoteIp, harborId).ConfigureAwait(false);
                    if (identity.DenyReason == null) continue;
                    _Logging.Warn(_Header + "ending the link of harbor " + harborId + ": " + identity.DenyReason);
                    closeLink();
                    return;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception e)
                {
                    _Logging.Warn(_Header + "could not check the credential of harbor " + harborId + ": " + e.ToString());
                }
            }
        }

        // The reason goes to a Harbor as the answer to its handshake, and to anything else as the reason the socket closes.
        private static async Task RefuseAsync(WebSocketSession session, string? correlationId, string reason)
        {
            await SendAsync(session, new HarborHandshakeAck { CorrelationId = correlationId, ProtocolVersion = HarborProtocol.Version, Accepted = false, Reason = reason }).ConfigureAwait(false);
            using CancellationTokenSource closing = new CancellationTokenSource(CloseTimeoutMs);
            try
            {
                // A close reason holds at most 123 bytes; the message above has all of it.
                await session.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Refused: see the handshake answer.", closing.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is WebSocketException || ex is InvalidOperationException || ex is ObjectDisposedException)
            {
                // The peer did not answer the close, or is gone.
            }
        }

        private static bool HasCredential(HttpContextBase ctx)
        {
            return !String.IsNullOrWhiteSpace(ctx.Request.Headers.Get("x-access-key")) || !String.IsNullOrWhiteSpace(ctx.Request.Headers.Get("Authorization"));
        }

        private string? RefuseWithoutCredential(string? remoteIp)
        {
            const string how = " Create one with: armada token create --kind harbor --harbor <harbor id>, or choose Pair This Harbor... in the Harbor app's Settings.";
            if (_Settings.RequireAuth) return "Authentication is required on this Admiral: this Harbor needs a Harbor token." + how;
            bool remoteIsLoopback = System.Net.IPAddress.TryParse(remoteIp ?? String.Empty, out System.Net.IPAddress? address) && System.Net.IPAddress.IsLoopback(address);
            if (!_ListenerIsLoopback || !remoteIsLoopback) return "A Harbor connecting from another host needs a Harbor token." + how;
            return null;
        }

        /// <summary>
        /// Authenticate the Harbor on the link upgrade. A presented credential (x-access-key, or an Authorization header)
        /// must be a Harbor credential that names the Harbor of the handshake (AG-2.6); the Harbor registers under that
        /// credential's tenant and user. A person's token is refused, so that no Harbor keeps one. Without a credential the
        /// link is accepted only when Harbor.RequireAuth is off, the Admiral listens on a loopback hostname, and the Harbor
        /// connects from loopback (the local Harbor app); it then keeps the tenant it names and has no owning user. The
        /// client-supplied x-user-guid header is never read: a user identity is only ever taken from a validated credential,
        /// so a credential-less Harbor cannot satisfy the user-scoped requireHarborForLaunch policy for a mission that has a
        /// user.
        /// </summary>
        private async Task<HarborLinkIdentity> AuthorizeAsync(HttpContextBase ctx, string? remoteIp, string? harborId)
        {
            string? accessKey = ctx.Request.Headers.Get("x-access-key");
            string? authorization = ctx.Request.Headers.Get("Authorization");
            string? requestedTenant = ctx.Request.Headers.Get("x-tenant-guid");
            bool presented = HasCredential(ctx);

            if (presented)
            {
                if (_Authenticate == null) return HarborLinkIdentity.Deny("This Admiral cannot validate Harbor tokens.");
                AuthContext auth = await _Authenticate(!String.IsNullOrWhiteSpace(authorization) ? authorization : "Bearer " + accessKey!.Trim(), null).ConfigureAwait(false);
                if (!auth.IsAuthenticated || String.IsNullOrEmpty(auth.UserId))
                    return HarborLinkIdentity.Deny("The Harbor token is not valid. Choose Pair This Harbor... in the Harbor app's Settings > General.");
                if (auth.CredentialKind != Armada.Core.Enums.CredentialKindEnum.Harbor)
                    return HarborLinkIdentity.Deny("This is not a Harbor token. Create one with: armada token create --kind harbor --harbor " + (String.IsNullOrEmpty(harborId) ? "<harbor id>" : harborId) + ", or choose Pair This Harbor... in the Harbor app's Settings.");
                if (String.IsNullOrEmpty(harborId) || !String.Equals(auth.CredentialScope, harborId, StringComparison.Ordinal))
                    return HarborLinkIdentity.Deny("The Harbor token belongs to another Harbor. Create one for this one with: armada token create --kind harbor --harbor " + (String.IsNullOrEmpty(harborId) ? "<harbor id>" : harborId) + ", or choose Pair This Harbor... in the Harbor app's Settings.");
                return HarborLinkIdentity.Allow(auth.TenantId, auth.UserId);
            }

            string? refused = RefuseWithoutCredential(remoteIp);
            return refused != null ? HarborLinkIdentity.Deny(refused) : HarborLinkIdentity.Allow(requestedTenant, null);
        }

        #endregion
    }
}
