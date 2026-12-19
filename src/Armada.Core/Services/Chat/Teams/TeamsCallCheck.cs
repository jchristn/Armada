namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Decides whether a call is from Microsoft Teams for one bot and one tenant: the signature first, then the channel, the
    /// tenant and the recipient. The Admiral asks it, and the Proxy before it relays a call to an Admiral. It keeps Microsoft's
    /// public keys and nothing of a call. Thread safe.
    /// </summary>
    public sealed class TeamsCallCheck
    {
        /// <summary>
        /// Most bytes of one call.
        /// </summary>
        public const int MaxBodyBytes = 256 * 1024;

        private readonly IOutboundAddressPolicy _Policy;
        private readonly TeamsTokenValidator _Validator;

        /// <summary>
        /// Instantiate for a process without a database. It reads Microsoft's keys from public addresses only.
        /// </summary>
        public TeamsCallCheck() : this(new OutboundAddressPolicy(), TimeProvider.System, new TeamsAddresses())
        {
        }

        internal TeamsCallCheck(IOutboundAddressPolicy policy, TimeProvider time, TeamsAddresses addresses)
        {
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Validator = new TeamsTokenValidator(addresses, time);
        }

        /// <summary>
        /// Check a call.
        /// </summary>
        /// <param name="bot">The bot it has to be for.</param>
        /// <param name="authorization">Its Authorization header, or null.</param>
        /// <param name="body">Its body.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>200 when it passed; 401 when Microsoft did not sign it for this bot, 403 for another tenant, bot or channel, 413 when it is too large, 503 when Microsoft's keys cannot be read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the bot or the body is null.</exception>
        public async Task<int> CheckAsync(TeamsBot bot, string? authorization, byte[] body, CancellationToken token = default)
        {
            return (await ReadAsync(bot, null, authorization, body, token).ConfigureAwait(false)).Status;
        }

        internal async Task<TeamsCallResult> ReadAsync(TeamsBot bot, string? tenantId, string? authorization, byte[] body, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(bot);
            ArgumentNullException.ThrowIfNull(body);
            if (body.Length > MaxBodyBytes) return new TeamsCallResult(413);
            TeamsActivity? activity = ChatHttp.Read<TeamsActivity>(Encoding.UTF8.GetString(body));
            try
            {
                int? refused = await _Validator.CheckAsync(new ChatHttp(_Policy, tenantId ?? String.Empty, "Microsoft"), authorization, bot.AppId, activity?.ServiceUrl, token).ConfigureAwait(false);
                if (refused != null) return new TeamsCallResult(refused.Value);
            }
            catch (ChatConnectorException)
            {
                return new TeamsCallResult(503);
            }

            return activity != null && activity.ChannelId == TeamsTokenValidator.Channel && IsFor(activity, bot) ? new TeamsCallResult(200, activity) : new TeamsCallResult(403);
        }

        // A multi-tenant bot would be called for other tenants too: only the connection's own counts.
        private static bool IsFor(TeamsActivity activity, TeamsBot bot)
        {
            string? tenant = activity.ChannelData?.Tenant?.Id ?? activity.Conversation?.TenantId;
            return String.Equals(tenant, bot.WorkspaceId, StringComparison.OrdinalIgnoreCase)
                && String.Equals(activity.Recipient?.Id, TeamsActivityReader.BotPrefix + bot.AppId, StringComparison.OrdinalIgnoreCase);
        }
    }
}
