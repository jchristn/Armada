namespace Armada.Core.Services.Chat
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat.Slack;

    /// <summary>
    /// One connection while this Admiral holds it: it opens the connector, opens it again when it broke, and handles and posts
    /// what waits. Everything stops when the lease ran out, because another Admiral may hold the connection then.
    /// </summary>
    internal sealed class ChatRunner : IChatReceiver
    {
        private const string _Header = "[ChatRunner] ";
        private static readonly TimeSpan _Idle = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan _MaxBackoff = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan _NamesEvery = TimeSpan.FromSeconds(15);
        private readonly ChatHost _Host;
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private readonly SemaphoreSlim _Signal = new SemaphoreSlim(0, 1);
        private Task _Run = Task.CompletedTask;
        private volatile IChatConnector? _Connector = null;
        private long _LeaseTicks;
        private int _Failures = 0;

        internal ChatRunner(ChatHost host, ChatConnection connection, DateTime leaseUntilUtc)
        {
            _Host = host;
            Connection = connection;
            LeaseUntilUtc = leaseUntilUtc;
        }

        internal ChatConnection Connection { get; }

        internal IChatConnector? Connector => _Connector;

        internal DateTime LeaseUntilUtc
        {
            get => new DateTime(Interlocked.Read(ref _LeaseTicks), DateTimeKind.Utc);
            set => Interlocked.Exchange(ref _LeaseTicks, value.Ticks);
        }

        internal void Start()
        {
            _Run = Task.Run(() => RunAsync(_Stop.Token));
        }

        internal void Wake()
        {
            try { _Signal.Release(); }
            catch (SemaphoreFullException) { }
            catch (ObjectDisposedException) { }
        }

        internal async Task StopAsync()
        {
            _Stop.Cancel();
            try { await _Run.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            _Stop.Dispose();
            _Signal.Dispose();
        }

        /// <inheritdoc />
        public async Task OnReadyAsync(CancellationToken token = default)
        {
            _Failures = 0;
            if (Connection.State == ChatConnectionStateEnum.Connected) return;
            Connection.ConnectedUtc = Now;
            await StateAsync(ChatConnectionStateEnum.Connected, null, null, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task OnEventAsync(ChatIncoming incoming, CancellationToken token = default)
        {
            return _Host.Intake.AcceptAsync(Connection, incoming, token);
        }

        private DateTime Now => _Host.Time.GetUtcNow().UtcDateTime;

        private async Task RunAsync(CancellationToken token)
        {
            bool recovered = false;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (!recovered)
                    {
                        await _Host.Intake.RecoverAsync(Connection, token).ConfigureAwait(false);
                        await _Host.Outbox.RecoverAsync(Connection.Id, token).ConfigureAwait(false);
                        if (_Host.OnTaken != null) await _Host.OnTaken(Connection, token).ConfigureAwait(false);
                        recovered = true;
                    }

                    ChatConnectorContext context = await _Host.Connections.OpenAsync(Connection, token).ConfigureAwait(false);
                    await using IChatConnector connector = _Host.Factory.Create(context);
                    await IdentifyAsync(await connector.ConnectAsync(token).ConfigureAwait(false), token).ConfigureAwait(false);
                    _Connector = connector;
                    await WorkAsync(connector, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    await FailAsync(ex, token).ConfigureAwait(false);
                }
                finally
                {
                    _Connector = null;
                }
            }
        }

        // Receiving and posting run side by side, and the end of one ends both.
        private async Task WorkAsync(IChatConnector connector, CancellationToken token)
        {
            using CancellationTokenSource both = CancellationTokenSource.CreateLinkedTokenSource(token);
            Task receive = Task.Run(() => connector.ReceiveAsync(this, both.Token), CancellationToken.None);
            Task pump = Task.Run(() => PumpAsync(connector, both.Token), CancellationToken.None);
            Task first = await Task.WhenAny(receive, pump).ConfigureAwait(false);
            both.Cancel();
            try { await Task.WhenAll(receive, pump).ConfigureAwait(false); }
            catch (Exception)
            {
                // The one that ended first says why.
            }

            await first.ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            throw new ChatConnectorException("closed", "The connection ended. It is opened again.", false);
        }

        private async Task PumpAsync(IChatConnector connector, CancellationToken token)
        {
            DateTime names = DateTime.MinValue;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                if (Now < LeaseUntilUtc)
                {
                    await _Host.Intake.ProcessAsync(Connection, connector, token).ConfigureAwait(false);
                    await _Host.Outbox.PumpAsync(Connection, connector, token).ConfigureAwait(false);
                    if (_Host.Intake.Names != null && Now >= names)
                    {
                        names = Now + _NamesEvery;
                        await _Host.Intake.Names.RefreshAsync(Connection, connector, token).ConfigureAwait(false);
                    }
                }

                await _Signal.WaitAsync(_Idle, token).ConfigureAwait(false);
            }
        }

        // Two connections of one app would share its events at random, so the second is refused.
        private async Task IdentifyAsync(ChatIdentity identity, CancellationToken token)
        {
            Connection.WorkspaceId = identity.WorkspaceId ?? Connection.WorkspaceId;
            Connection.WorkspaceName = identity.WorkspaceName;
            Connection.AppId = identity.AppId ?? Connection.AppId;
            Connection.BotUserId = identity.BotUserId;
            if (identity.MissingPermissions != null) Connection.MissingPermissions = SlackPermissions.Describe(String.Join(",", identity.MissingPermissions));
            foreach (ChatConnection other in await _Host.Database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false))
            {
                if (other.Id == Connection.Id) break;
                if (other.Provider == Connection.Provider && other.BotUserId != null && other.BotUserId == Connection.BotUserId && other.WorkspaceId == Connection.WorkspaceId)
                    throw new ChatConnectorException("app_in_use", other.TenantId == Connection.TenantId
                        ? "Another chat connection of this Admiral uses the same app in the same workspace. Create an app of its own for this one, or delete the other connection."
                        : "This app is in use already in this workspace. Create an app of its own for this connection.", true);
            }
        }

        private async Task FailAsync(Exception ex, CancellationToken token)
        {
            ChatConnectorException? known = ex as ChatConnectorException;
            _Failures++;
            string code = known?.Code ?? "error";
            ChatTelemetry.Failed(Connection.Provider, ChatTelemetry.ConnectionPart, code);
            string error = known?.Message ?? "The connection failed. The Admiral's log says more, and it is tried again.";
            if (known == null) _Host.Logging.Warn(_Header + "connection " + Connection.Id + " failed: " + ex.ToString());
            else _Host.Logging.Warn(_Header + "connection " + Connection.Id + " failed: " + code);
            TimeSpan wait = known?.IsPermanent == true ? _MaxBackoff : known?.RetryAfter ?? TimeSpan.FromSeconds(Math.Min(_MaxBackoff.TotalSeconds, Math.Pow(2, Math.Min(_Failures, 10))));
            try
            {
                await StateAsync(ChatConnectionStateEnum.Failed, code, error, token).ConfigureAwait(false);
                // A change by a person starts a new runner at once, so this wait only paces the same attempt.
                await Task.Delay(wait, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception inner)
            {
                _Host.Logging.Warn(_Header + "the state of " + Connection.Id + " was not stored: " + inner.Message);
                await Task.Delay(_Idle, CancellationToken.None).ConfigureAwait(false);
            }
        }

        private async Task StateAsync(ChatConnectionStateEnum state, string? code, string? error, CancellationToken token)
        {
            Connection.State = state;
            Connection.LastErrorCode = code;
            Connection.LastError = error;
            if (await _Host.Database.ChatConnections.RecordStateAsync(Connection, _Host.Owner, token).ConfigureAwait(false)) _Host.OnState?.Invoke(Connection);
        }
    }
}
