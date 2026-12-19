namespace Armada.Core.Services.Chat
{
    using System;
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

        /// <inheritdoc />
        public IChatConnector Create(ChatConnectorContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            switch (context.Connection.Provider)
            {
                case ChatProviderEnum.Slack: return new SlackConnector(context, _Policy, _Logging);
                case ChatProviderEnum.Teams: return new TeamsConnector(context, _Policy, _Logging);
                default: throw new ChatConnectorException("unsupported", "This Admiral does not know the chat service " + context.Connection.Provider + ".", true);
            }
        }
    }
}
