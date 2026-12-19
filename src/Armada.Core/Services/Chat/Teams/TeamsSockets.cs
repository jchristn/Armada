namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Chat;
    using SyslogLogging;

    /// <summary>
    /// Microsoft's socket mode, a public preview: one SignalR socket in each region, opened by the Admiral, each on its own.
    /// It follows https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/connect-agent-without-sdk.
    /// </summary>
    internal sealed class TeamsSockets
    {
        private const string _Header = "[TeamsSockets] ";
        private static readonly TimeSpan _RefreshBefore = TimeSpan.FromSeconds(60);
        private readonly ChatHttp _Http;
        private readonly TeamsTokenSource _Tokens;
        private readonly TeamsAddresses _Addresses;
        private readonly string _AppId;
        private readonly LoggingModule _Logging;

        internal TeamsSockets(ChatHttp http, TeamsTokenSource tokens, TeamsAddresses addresses, string appId, LoggingModule logging)
        {
            _Http = http;
            _Tokens = tokens;
            _Addresses = addresses;
            _AppId = appId;
            _Logging = logging;
        }

        // Fails when a region may not connect at all, because a person has to change something then.
        internal async Task RunAsync(IChatReceiver receiver, CancellationToken token)
        {
            using CancellationTokenSource all = CancellationTokenSource.CreateLinkedTokenSource(token);
            List<Task> regions = _Addresses.Sockets.Select(address => Task.Run(() => RunRegionAsync(address, receiver, all.Token), CancellationToken.None)).ToList();
            Task first = await Task.WhenAny(regions).ConfigureAwait(false);
            all.Cancel();
            try { await Task.WhenAll(regions).ConfigureAwait(false); }
            catch (Exception)
            {
                // The one that ended first says why.
            }

            await first.ConfigureAwait(false);
        }

        private async Task RunRegionAsync(string address, IChatReceiver receiver, CancellationToken token)
        {
            List<Task> retiring = new List<Task>();
            TeamsSocket? socket = null;
            try
            {
                socket = await OpenAsync(address, receiver, null, token).ConfigureAwait(false);
                while (true)
                {
                    TimeSpan life = socket.Lifetime - _RefreshBefore;
                    Task refresh = Task.Delay(life > TimeSpan.Zero ? life : socket.Lifetime / 2, token);
                    Task ended = await Task.WhenAny(socket.Closed, refresh).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    TeamsSocket old = socket;
                    if (ended == refresh)
                    {
                        socket = await OpenAsync(address, receiver, old.ConnectionId, token).ConfigureAwait(false);
                        retiring.RemoveAll(t => t.IsCompleted);
                        retiring.Add(old.RetireAsync(token));
                        continue;
                    }

                    socket = null;
                    await old.DisposeAsync().ConfigureAwait(false);
                    if (old.EndedForGood) throw new ChatConnectorException("socket_mode_disabled", "Socket mode is turned off for this bot. Turn it on in the Teams Developer Portal, or choose HTTPS here.", true);
                    _Logging.Debug(_Header + "a socket ended and is opened again");
                    socket = await OpenAsync(address, receiver, null, token).ConfigureAwait(false);
                }
            }
            finally
            {
                if (socket != null) await socket.DisposeAsync().ConfigureAwait(false);
                await Task.WhenAll(retiring).ConfigureAwait(false);
            }
        }

        private async Task<TeamsSocket> OpenAsync(string address, IChatReceiver receiver, string? replaces, CancellationToken token)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return await TeamsSocket.OpenAsync(_Http, _Tokens, _Addresses, address, _AppId, receiver, replaces, token).ConfigureAwait(false);
                }
                catch (ChatConnectorException ex) when (!ex.IsPermanent)
                {
                    TimeSpan wait = ex.RetryAfter ?? TimeSpan.FromSeconds(Math.Min(15, Math.Pow(2, Math.Min(attempt, 4))) * (0.8 + Random.Shared.NextDouble() * 0.4));
                    _Logging.Debug(_Header + "a region did not connect (" + ex.Code + "), attempt " + (attempt + 1));
                    await Task.Delay(wait, token).ConfigureAwait(false);
                }
            }
        }
    }
}
