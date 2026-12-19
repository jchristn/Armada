namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Holds the chat connections of this Admiral (AG-16.2). A connection is held by one Admiral at a time, by a lease in the
    /// database: the one that has it receives, handles and posts, and another takes over when the lease runs out. Thread safe.
    /// </summary>
    public sealed class ChatHost : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>
        /// How long a lease holds without being renewed.
        /// </summary>
        public static readonly TimeSpan LeaseTime = TimeSpan.FromSeconds(30);

        /// <summary>
        /// The name this Admiral holds leases under, new for every process.
        /// </summary>
        public string Owner { get; } = Constants.IdGenerator.GenerateKSortable("adm_", 24);

        /// <summary>
        /// Called when the state of a connection changed.
        /// </summary>
        public Action<ChatConnection>? OnState { get; set; } = null;

        /// <summary>
        /// Called once after a connection was taken over, to post what an Admiral that stopped left behind, or null.
        /// </summary>
        public Func<ChatConnection, CancellationToken, Task>? OnTaken { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[ChatHost] ";
        private readonly DatabaseDriver _Database;
        private readonly ChatConnectionService _Connections;
        private readonly IChatConnectorFactory _Factory;
        private readonly ChatIntake _Intake;
        private readonly ChatOutbox _Outbox;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Pass = new SemaphoreSlim(1, 1);
        private readonly ConcurrentDictionary<string, ChatRunner> _Runners = new ConcurrentDictionary<string, ChatRunner>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="connections">Opens the credentials.</param>
        /// <param name="factory">Makes the connectors.</param>
        /// <param name="intake">Takes what arrives.</param>
        /// <param name="outbox">Posts.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than the clock is null.</exception>
        public ChatHost(DatabaseDriver database, ChatConnectionService connections, IChatConnectorFactory factory, ChatIntake intake, ChatOutbox outbox, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Connections = connections ?? throw new ArgumentNullException(nameof(connections));
            _Factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take and renew leases, start what is new or changed, and stop what was turned off, deleted or lost. Call it every few
        /// seconds, well within <see cref="LeaseTime"/>.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many connections this Admiral holds.</returns>
        public async Task<int> PassAsync(CancellationToken token = default)
        {
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                List<ChatConnection> enabled = await _Database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false);
                foreach (string gone in _Runners.Keys.Where(id => enabled.All(c => c.Id != id)).ToList()) await StopAsync(gone, true).ConfigureAwait(false);
                foreach (ChatConnection connection in enabled)
                {
                    DateTime now = _Time.GetUtcNow().UtcDateTime;
                    if (!await _Database.ChatConnections.TryLeaseAsync(connection.Id, Owner, now, now + LeaseTime, token).ConfigureAwait(false))
                    {
                        await StopAsync(connection.Id, false).ConfigureAwait(false);
                        continue;
                    }

                    if (_Runners.TryGetValue(connection.Id, out ChatRunner? running))
                    {
                        if (running.Connection.LastUpdateUtc == connection.LastUpdateUtc)
                        {
                            running.LeaseUntilUtc = now + LeaseTime;
                            continue;
                        }

                        await StopAsync(connection.Id, false).ConfigureAwait(false);
                    }

                    ChatRunner runner = new ChatRunner(this, connection, now + LeaseTime);
                    _Runners[connection.Id] = runner;
                    runner.Start();
                }

                return _Runners.Count;
            }
            finally
            {
                _Pass.Release();
            }
        }

        /// <summary>
        /// Handle and post at once what waits on a connection, if this Admiral holds it.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        public void Wake(string connectionId)
        {
            if (connectionId != null && _Runners.TryGetValue(connectionId, out ChatRunner? runner)) runner.Wake();
        }

        /// <summary>
        /// Ask the service of a connection about a channel. Any Admiral can ask, also while the connection is down.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="channelId">The provider's id of the channel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The channel, or null when the service knows none of that id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        /// <exception cref="ChatConnectorException">Thrown when the service does not say.</exception>
        public async Task<ChatChannel?> LookUpAsync(ChatConnection connection, string channelId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            IChatConnector? connector = _Runners.TryGetValue(connection.Id, out ChatRunner? runner) ? runner.Connector : null;
            if (connector == null && !connection.Enabled) throw new ChatConnectorException("off", "The connection is turned off. Turn it on, then check again.", true);
            if (connector != null) return await connector.FindChannelAsync(channelId, token).ConfigureAwait(false);
            await using IChatConnector once = _Factory.Create(await _Connections.OpenAsync(connection, token).ConfigureAwait(false));
            return await once.FindChannelAsync(channelId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop every connection and give up its lease, so that another Admiral can take it at once.
        /// </summary>
        /// <returns>Task.</returns>
        public async ValueTask DisposeAsync()
        {
            await _Pass.WaitAsync().ConfigureAwait(false);
            try
            {
                foreach (string id in _Runners.Keys.ToList()) await StopAsync(id, true).ConfigureAwait(false);
            }
            finally
            {
                _Pass.Release();
            }
        }

        #endregion

        #region Private-Methods

        private async Task StopAsync(string connectionId, bool release)
        {
            if (_Runners.TryRemove(connectionId, out ChatRunner? runner)) await runner.StopAsync().ConfigureAwait(false);
            else if (!release) return;
            if (release) await _Database.ChatConnections.ReleaseLeaseAsync(connectionId, Owner).ConfigureAwait(false);
        }

        internal DatabaseDriver Database => _Database;

        internal ChatConnectionService Connections => _Connections;

        internal IChatConnectorFactory Factory => _Factory;

        internal ChatIntake Intake => _Intake;

        internal ChatOutbox Outbox => _Outbox;

        internal TimeProvider Time => _Time;

        internal LoggingModule Logging => _Logging;

        #endregion
    }
}
