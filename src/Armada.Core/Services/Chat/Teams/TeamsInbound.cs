namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Text;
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
        public const int MaxBodyBytes = 256 * 1024;

        private readonly DatabaseDriver _Database;
        private readonly ChatIntake _Intake;
        private readonly IOutboundAddressPolicy _Policy;
        private readonly TeamsTokenValidator _Validator;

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
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Validator = new TeamsTokenValidator(addresses, time ?? TimeProvider.System);
        }

        /// <summary>
        /// Take a call.
        /// </summary>
        /// <param name="connectionId">The connection its path names.</param>
        /// <param name="authorization">Its Authorization header, or null.</param>
        /// <param name="body">Its body.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The HTTP status to answer: 200, 400, 401, 403, 404, 413, 501 for a button, which nothing takes yet, or 503 when Microsoft's keys cannot be read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the body is null.</exception>
        public async Task<int> ReceiveAsync(string? connectionId, string? authorization, byte[] body, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(body);
            if (body.Length > MaxBodyBytes) return 413;
            ChatConnection? connection = String.IsNullOrEmpty(connectionId) ? null : await _Database.ChatConnections.ReadAsync(connectionId, token).ConfigureAwait(false);
            if (connection == null || !connection.Enabled || connection.Provider != ChatProviderEnum.Teams || connection.Delivery != ChatDeliveryEnum.Https || connection.AppId == null) return 404;
            TeamsActivity? activity = ChatHttp.Read<TeamsActivity>(Encoding.UTF8.GetString(body));
            try
            {
                int? refused = await _Validator.CheckAsync(new ChatHttp(_Policy, connection.TenantId, "Microsoft"), authorization, connection.AppId, activity?.ServiceUrl, token).ConfigureAwait(false);
                if (refused != null) return refused.Value;
            }
            catch (ChatConnectorException)
            {
                return 503;
            }

            if (activity == null) return 400;
            if (activity.ChannelId != TeamsTokenValidator.Channel || !IsFor(activity, connection)) return 403;
            if (activity.Type == "invoke") return 501;
            ChatIncoming? incoming = TeamsActivityReader.Read(activity, connection.AppId);
            if (incoming != null) await _Intake.AcceptAsync(connection, incoming, token).ConfigureAwait(false);
            return 200;
        }

        // A multi-tenant bot would be called for other tenants too: only the connection's own counts.
        private static bool IsFor(TeamsActivity activity, ChatConnection connection)
        {
            string? tenant = activity.ChannelData?.Tenant?.Id ?? activity.Conversation?.TenantId;
            return String.Equals(tenant, connection.WorkspaceId, StringComparison.OrdinalIgnoreCase)
                && String.Equals(activity.Recipient?.Id, TeamsActivityReader.BotPrefix + connection.AppId, StringComparison.OrdinalIgnoreCase);
        }
    }
}
