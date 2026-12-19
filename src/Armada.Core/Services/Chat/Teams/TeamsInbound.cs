namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Takes the calls of Microsoft Teams over public HTTPS. Nothing of a call is used before its signature was checked, and then
    /// the tenant and the bot must be those of the connection. Any Admiral may take a call: it stores the event, and the one
    /// that holds the connection handles it. Thread safe.
    /// </summary>
    public sealed class TeamsInbound
    {
        /// <summary>
        /// Most bytes of one call.
        /// </summary>
        public const int MaxBodyBytes = TeamsCallCheck.MaxBodyBytes;

        private readonly DatabaseDriver _Database;
        private readonly ChatIntake _Intake;
        private readonly TeamsCallCheck _Check;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="intake">Takes the events.</param>
        /// <param name="policy">Outbound address policy, for reading Microsoft's keys.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than the clock is null.</exception>
        public TeamsInbound(DatabaseDriver database, ChatIntake intake, IOutboundAddressPolicy policy, TimeProvider? time = null) : this(database, intake, policy, time, new TeamsAddresses())
        {
        }

        internal TeamsInbound(DatabaseDriver database, ChatIntake intake, IOutboundAddressPolicy policy, TimeProvider? time, TeamsAddresses addresses)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
            Addresses = addresses;
            _Check = new TeamsCallCheck(policy, time ?? TimeProvider.System, addresses);
        }

        internal TeamsAddresses Addresses { get; }

        /// <summary>
        /// Take a call.
        /// </summary>
        /// <param name="connectionId">The connection its path names.</param>
        /// <param name="authorization">Its Authorization header, or null.</param>
        /// <param name="body">Its body.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The HTTP status to answer: 200, 401, 403, 404, 413, 501 for a button, which nothing takes yet, or 503 when Microsoft's keys cannot be read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the body is null.</exception>
        public async Task<int> ReceiveAsync(string? connectionId, string? authorization, byte[] body, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(body);
            if (body.Length > MaxBodyBytes) return 413;
            ChatConnection? connection = String.IsNullOrEmpty(connectionId) ? null : await _Database.ChatConnections.ReadAsync(connectionId, token).ConfigureAwait(false);
            if (connection == null || !connection.Enabled || connection.Provider != ChatProviderEnum.Teams || connection.Delivery != ChatDeliveryEnum.Https || connection.AppId == null) return 404;
            TeamsBot bot = new TeamsBot { ConnectionId = connection.Id, AppId = connection.AppId, WorkspaceId = connection.WorkspaceId ?? String.Empty };
            TeamsCallResult result = await _Check.ReadAsync(bot, connection.TenantId, authorization, body, token).ConfigureAwait(false);
            TeamsActivity? activity = result.Activity;
            if (activity == null)
            {
                ChatTelemetry.Failed(connection.Provider, ChatTelemetry.CallPart, "http_" + result.Status);
                return result.Status;
            }

            if (activity.Type == "invoke") return 501;
            ChatIncoming? incoming = TeamsActivityReader.Read(activity, connection.AppId);
            if (incoming != null) await _Intake.AcceptAsync(connection, incoming, token).ConfigureAwait(false);
            return 200;
        }
    }
}
