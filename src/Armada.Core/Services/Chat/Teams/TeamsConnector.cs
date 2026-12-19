namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Enums;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Microsoft Teams (AG-16.2). It posts over Microsoft's REST API. It receives over public HTTPS, where
    /// <see cref="TeamsInbound"/> checks each call, or, as a preview of Microsoft, over a socket it opens
    /// (<see cref="TeamsSockets"/>).
    /// </summary>
    internal sealed class TeamsConnector : IChatConnector
    {
        private const int _MaxSummary = 250;
        private readonly ChatConnectorContext _Context;
        private readonly ChatHttp _Http;
        private readonly TeamsAddresses _Addresses;
        private readonly TeamsTokenSource _Tokens;
        private readonly LoggingModule _Logging;

        internal TeamsConnector(ChatConnectorContext context, IOutboundAddressPolicy policy, LoggingModule logging, TeamsAddresses? addresses = null)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Addresses = addresses ?? new TeamsAddresses();
            _Http = new ChatHttp(policy, context.Connection.TenantId, "Microsoft Teams");
            _Tokens = new TeamsTokenSource(_Http, context, _Addresses);
        }

        /// <inheritdoc />
        public async Task<ChatIdentity> ConnectAsync(CancellationToken token = default)
        {
            await _Tokens.GetAsync(true, token).ConfigureAwait(false);
            return new ChatIdentity { WorkspaceId = _Context.Connection.WorkspaceId, AppId = _Context.Connection.AppId, BotUserId = TeamsActivityReader.BotPrefix + _Context.Connection.AppId };
        }

        /// <inheritdoc />
        public async Task ReceiveAsync(IChatReceiver receiver, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(receiver);
            if (_Context.Connection.Delivery == ChatDeliveryEnum.Socket)
            {
                await new TeamsSockets(_Http, _Tokens, _Addresses, _Context.Connection.AppId ?? "", _Logging).RunAsync(receiver, token).ConfigureAwait(false);
                return;
            }

            // Microsoft calls the Admiral, and TeamsInbound takes the calls.
            await receiver.OnReadyAsync(token).ConfigureAwait(false);
            await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string> SendAsync(ChatOutgoing message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            string path = Conversation(message.ChannelId) + (message.ThreadId == null ? "/activities" : "/replyChains/" + Uri.EscapeDataString(message.ThreadId));
            string body = await CallAsync(HttpMethod.Post, path, message, token).ConfigureAwait(false);
            return ChatHttp.Read<TeamsPosted>(body)?.Id ?? throw new ChatConnectorException("bad_answer", "Microsoft Teams did not say which message it posted.", false);
        }

        /// <inheritdoc />
        public async Task UpdateAsync(string messageId, ChatOutgoing message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            ArgumentNullException.ThrowIfNull(message);
            await CallAsync(HttpMethod.Put, Conversation(message.ChannelId) + "/activities/" + Uri.EscapeDataString(messageId), message, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ChatChannel?> FindChannelAsync(string channelId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            // Teams tells a bot a channel's name only together with its team, which a channel id does not name. Who is in it, it
            // tells only an app that is installed there, and that is what matters here.
            string service = await ServiceAsync(token).ConfigureAwait(false);
            for (bool fresh = false; ; fresh = true)
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, service.TrimEnd('/') + "/" + Conversation(channelId) + "/pagedmembers");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _Tokens.GetAsync(fresh, token).ConfigureAwait(false));
                ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
                if (answer.IsSuccess) return new ChatChannel { Id = channelId, AppIsIn = true };
                if (answer.Status == 401 && !fresh) continue;
                if (answer.Status == 403 || answer.Status == 404) return new ChatChannel { Id = channelId, AppIsIn = false };
                throw Failure(answer);
            }
        }

        /// <inheritdoc />
        public Task<string?> FindNameAsync(string accountId, CancellationToken token = default)
        {
            // Every message of Teams carries the name of who wrote it.
            return Task.FromResult<string?>(null);
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }

        private static string NameOf(ChatMention mention)
        {
            return mention.Name.Replace("<", "", StringComparison.Ordinal).Replace(">", "", StringComparison.Ordinal);
        }

        private async Task<string> ServiceAsync(CancellationToken token)
        {
            return (_Context.ServiceUrl == null ? null : await _Context.ServiceUrl(token).ConfigureAwait(false)) ?? _Addresses.Service;
        }

        private static string Conversation(string channelId)
        {
            return "v3/conversations/" + Uri.EscapeDataString(channelId);
        }

        private async Task<string> CallAsync(HttpMethod method, string path, ChatOutgoing message, CancellationToken token)
        {
            string service = await ServiceAsync(token).ConfigureAwait(false);
            string body = String.Concat(message.Mentions.Select(m => "<at>" + NameOf(m) + "</at> ")) + message.Text;
            string text = String.IsNullOrEmpty(message.AuthorName) ? body : "**" + message.AuthorName + "** (agent)\n\n" + body;
            TeamsActivity activity = new TeamsActivity { Type = "message", Text = text, TextFormat = "markdown" };
            if (message.Card != null)
                activity = new TeamsActivity { Type = "message", Summary = ChatText.Short(message.Text, _MaxSummary), Attachments = new List<TeamsAttachment> { TeamsCards.Build(message, message.Card) } };
            if (message.Mentions.Count > 0)
                activity.Entities = message.Mentions.Select(m => new TeamsEntity { Type = "mention", Text = "<at>" + NameOf(m) + "</at>", Mentioned = new TeamsAccount { Id = m.AccountId, Name = NameOf(m) } }).ToList();
            for (bool fresh = false; ; fresh = true)
            {
                using HttpRequestMessage request = new HttpRequestMessage(method, service.TrimEnd('/') + "/" + path);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _Tokens.GetAsync(fresh, token).ConfigureAwait(false));
                request.Content = ChatHttp.Body(activity);
                ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
                if (answer.IsSuccess) return answer.Body;
                // A token can be refused before its time, once.
                if (answer.Status == 401 && !fresh) continue;
                throw Failure(answer);
            }
        }

        private static ChatConnectorException Failure(ChatHttpAnswer answer)
        {
            string code = "http_" + answer.Status;
            switch (answer.Status)
            {
                case 401: return new ChatConnectorException(code, "Microsoft Teams does not accept the app's token. Check that the bot and the app registration are the same app.", true);
                case 403: return new ChatConnectorException(code, "Microsoft Teams does not let the app post here. Install it in this team, or for this person, and note that it cannot post in a private channel.", true);
                case 404: return new ChatConnectorException(code, "Microsoft Teams knows no such channel or thread, or the app is not installed there.", true);
                case 413: return new ChatConnectorException(code, "The text is larger than Microsoft Teams takes.", true);
                default: return new ChatConnectorException(code, "Microsoft Teams answered " + answer.Status + ".", answer.Status >= 400 && answer.Status < 500 && answer.Status != 408 && answer.Status != 412, answer.RetryAfter);
            }
        }
    }
}
