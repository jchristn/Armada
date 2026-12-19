namespace Armada.Core.Services.Chat
{
    using System;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services.Chat.Slack;
    using Armada.Core.Services.Chat.Teams;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Makes the connector of each chat service.
    /// </summary>
    public sealed class ChatConnectorFactory : IChatConnectorFactory
    {
        private readonly IOutboundAddressPolicy _Policy;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="policy">Outbound address policy.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatConnectorFactory(IOutboundAddressPolicy policy, LoggingModule logging)
        {
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        // Only a test names others than Microsoft's.
        internal TeamsAddresses Teams { get; } = new TeamsAddresses();

        // Only a test puts its own in the place of both services.
        internal IChatConnectorFactory? StandIn { get; set; } = null;

        /// <summary>
        /// Create what takes the calls of Teams, at the same addresses of Microsoft as the connectors.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="intake">Takes the events.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <returns>The receiver.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the intake is null.</exception>
        public TeamsInbound Inbound(DatabaseDriver database, ChatIntake intake, TimeProvider? time = null)
        {
            return new TeamsInbound(database, intake, _Policy, time, Teams);
        }

        /// <inheritdoc />
        public IChatConnector Create(ChatConnectorContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (StandIn != null) return StandIn.Create(context);
            switch (context.Connection.Provider)
            {
                case ChatProviderEnum.Slack: return new SlackConnector(context, _Policy, _Logging);
                case ChatProviderEnum.Teams: return new TeamsConnector(context, _Policy, _Logging, Teams);
                default: throw new ChatConnectorException("unsupported", "This Admiral does not know the chat service " + context.Connection.Provider + ".", true);
            }
        }
    }
}
