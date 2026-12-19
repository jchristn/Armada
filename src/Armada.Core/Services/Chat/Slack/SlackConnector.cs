namespace Armada.Core.Services.Chat.Slack
{
    using System;
    using System.Linq;
    using System.Buffers;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Enums;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Slack over Socket Mode (AG-16.2): the Admiral opens a WebSocket and needs no public address. The app-level token opens the
    /// socket and the bot token does everything else. An envelope is acknowledged after its event was stored. Slack closes a
    /// socket every few hours and says so first: the next one is open before the old one ends, so nothing falls in between.
    /// </summary>
    internal sealed class SlackConnector : IChatConnector
    {
        internal const string DefaultBaseUrl = "https://slack.com/api/";

        private const string _Header = "[SlackConnector] ";
        private const int _MaxListPages = 20;
        private const int _MaxMessageBytes = 4 * 1024 * 1024;
        private static readonly TimeSpan _Drain = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan _Opening = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _TooShort = TimeSpan.FromSeconds(10);
        private readonly ChatConnectorContext _Context;
        private readonly ChatHttp _Http;
        private readonly LoggingModule _Logging;
        private readonly string _BaseUrl;
        private string? _BotUserId = null;
        private string? _BotId = null;
        private volatile bool _PlainName = false;

        internal SlackConnector(ChatConnectorContext context, IOutboundAddressPolicy policy, LoggingModule logging, string baseUrl = DefaultBaseUrl)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Http = new ChatHttp(policy, context.Connection.TenantId, "Slack");
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _BaseUrl = baseUrl;
        }

        // A socket whose other end is gone is noticed within twice this time.
        internal TimeSpan KeepAlive { get; set; } = TimeSpan.FromSeconds(20);

        /// <inheritdoc />
        public async Task<ChatIdentity> ConnectAsync(CancellationToken token = default)
        {
            SlackAnswer answer = await CallAsync("auth.test", null, _Context.Secret, token).ConfigureAwait(false);
            _BotUserId = answer.UserId;
            _BotId = answer.BotId;
            if (String.IsNullOrEmpty(_BotUserId) || String.IsNullOrEmpty(_BotId)) throw SlackErrors.For("not_allowed_token_type", null);
            return new ChatIdentity { WorkspaceId = answer.TeamId, WorkspaceName = answer.Team, BotUserId = _BotUserId, MissingPermissions = SlackPermissions.MissingFrom(answer.Scopes) };
        }

        /// <inheritdoc />
        public async Task ReceiveAsync(IChatReceiver receiver, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(receiver);
            List<Task> draining = new List<Task>();
            using CancellationTokenSource drains = CancellationTokenSource.CreateLinkedTokenSource(token);
            try
            {
                while (true)
                {
                    draining.RemoveAll(t => t.IsCompleted);
                    ClientWebSocket socket = await OpenAsync(token).ConfigureAwait(false);
                    bool replaced = false;
                    long opened = Environment.TickCount64;
                    try
                    {
                        replaced = await ReadAsync(socket, receiver, true, token).ConfigureAwait(false);
                        if (replaced) draining.Add(DrainAsync(socket, receiver, drains.Token));
                        else if (Environment.TickCount64 - opened < _TooShort.TotalMilliseconds) throw new ChatConnectorException("closed", "Slack closed the connection. Armada opens it again.", false);
                    }
                    catch (Exception ex) when (ex is WebSocketException || ex is IOException || (ex is OperationCanceledException && !token.IsCancellationRequested))
                    {
                        throw _Http.Unreachable(ex);
                    }
                    finally
                    {
                        if (!replaced) socket.Dispose();
                    }
                }
            }
            finally
            {
                drains.Cancel();
                await Task.WhenAll(draining).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<string> SendAsync(ChatOutgoing message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            bool named = !String.IsNullOrEmpty(message.AuthorName);
            if (named && !_PlainName)
            {
                try
                {
                    return await PostAsync(message, true, token).ConfigureAwait(false);
                }
                catch (ChatConnectorException ex) when (ex.Code == SlackErrors.MissingScope)
                {
                    // The app may not post under another name: the name goes into the text from now on.
                    _PlainName = true;
                }
            }

            return await PostAsync(message, false, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task UpdateAsync(string messageId, ChatOutgoing message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            ArgumentNullException.ThrowIfNull(message);
            await CallAsync("chat.update", new SlackPost { Channel = message.ChannelId, Ts = messageId, Text = TextOf(message, _PlainName), Blocks = SlackCards.Build(message) }, _Context.Secret, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ChatChannel?> FindChannelAsync(string channelId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (channelId.StartsWith('#')) return await FindByNameAsync(channelId.Substring(1), token).ConfigureAwait(false);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, _BaseUrl + "conversations.info?channel=" + Uri.EscapeDataString(channelId));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _Context.Secret);
            ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
            SlackChannelAnswer? read = ChatHttp.Read<SlackChannelAnswer>(answer.Body);
            if (read?.Error == "channel_not_found") return null;
            if (read?.Ok != true || read.Channel == null) throw SlackErrors.For(read?.Error, answer.RetryAfter);
            return Describe(channelId, read.Channel);
        }

        /// <inheritdoc />
        public async Task<string?> FindNameAsync(string accountId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(accountId)) throw new ArgumentNullException(nameof(accountId));
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, _BaseUrl + "users.info?user=" + Uri.EscapeDataString(accountId));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _Context.Secret);
            ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
            SlackUserAnswer? read = ChatHttp.Read<SlackUserAnswer>(answer.Body);
            if (read?.Error == "user_not_found" || read?.Error == "user_not_visible") return null;
            if (read?.Ok != true || read.User == null) throw SlackErrors.For(read?.Error, answer.RetryAfter);
            // Slack leaves the display name empty for whoever chose none.
            return new[] { read.User.Profile?.DisplayName, read.User.Profile?.RealName, read.User.RealName, read.User.Name }.FirstOrDefault(n => !String.IsNullOrWhiteSpace(n))?.Trim();
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }

        private static ChatChannel Describe(string id, SlackChannel channel)
        {
            return new ChatChannel { Id = id, Name = channel.Name, HasOutsidePeople = channel.IsExtShared == true, AppIsIn = channel.IsMember, IsArchived = channel.IsArchived == true };
        }

        // Slack finds no channel by its name, so this reads the list: the public channels, and the private ones that the app is in.
        private async Task<ChatChannel?> FindByNameAsync(string name, CancellationToken token)
        {
            string? cursor = null;
            for (int page = 0; page < _MaxListPages; page++)
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, _BaseUrl + "conversations.list?exclude_archived=true&limit=1000&types=public_channel,private_channel" + (cursor == null ? String.Empty : "&cursor=" + Uri.EscapeDataString(cursor)));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _Context.Secret);
                ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
                SlackChannelListAnswer? read = ChatHttp.Read<SlackChannelListAnswer>(answer.Body);
                if (read?.Ok != true || read.Channels == null) throw SlackErrors.For(read?.Error, answer.RetryAfter);
                SlackChannel? found = read.Channels.FirstOrDefault(c => !String.IsNullOrEmpty(c.Id) && String.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
                if (found != null) return Describe(found.Id!, found);
                cursor = read.Metadata?.NextCursor;
                if (String.IsNullOrEmpty(cursor)) return null;
            }

            throw new ChatConnectorException("too_many", "The workspace has too many channels to look one up by name.", false);
        }

        private async Task<string> PostAsync(ChatOutgoing message, bool underName, CancellationToken token)
        {
            SlackAnswer answer = await CallAsync("chat.postMessage", new SlackPost
            {
                Channel = message.ChannelId,
                ThreadTs = message.ThreadId,
                Text = TextOf(message, !underName),
                Blocks = SlackCards.Build(message),
                Username = underName ? message.AuthorName + " (agent)" : null,
                IconEmoji = underName ? ":robot_face:" : null,
                UnfurlLinks = false,
                UnfurlMedia = false
            }, _Context.Secret, token).ConfigureAwait(false);
            return answer.Ts ?? throw SlackErrors.For(null, null);
        }

        private static string TextOf(ChatOutgoing message, bool withName)
        {
            // The ids come from linked accounts and never from the text, in which a mention is only words.
            string text = String.Concat(message.Mentions.Select(m => "<@" + SlackText.Escape(m.AccountId) + "> ")) + SlackText.FromMarkdown(message.Text);
            return withName && !String.IsNullOrEmpty(message.AuthorName) ? "*" + SlackText.Escape(message.AuthorName) + "* (agent)\n" + text : text;
        }

        private async Task<SlackAnswer> CallAsync(string method, SlackPost? body, string secret, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _BaseUrl + method);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
            request.Content = body == null ? new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>()) : ChatHttp.Body(body);
            ChatHttpAnswer answer = await _Http.SendAsync(request, token).ConfigureAwait(false);
            SlackAnswer? read = ChatHttp.Read<SlackAnswer>(answer.Body);
            if (read?.Ok != true) throw SlackErrors.For(read?.Error, answer.RetryAfter);
            read.Scopes = answer.Scopes;
            return read;
        }

        private async Task<ClientWebSocket> OpenAsync(CancellationToken token)
        {
            SlackAnswer answer = await CallAsync("apps.connections.open", null, _Context.AppSecret, token).ConfigureAwait(false);
            if (!Uri.TryCreate(answer.Url, UriKind.Absolute, out Uri? address) || (address.Scheme != "wss" && address.Scheme != "ws")) throw SlackErrors.For(null, null);
            // The tokens never travel over an open socket, but what people write does.
            if (address.Scheme != "wss" && _BaseUrl.StartsWith("https:", StringComparison.Ordinal)) throw new ChatConnectorException("insecure_address", "Slack named an address without encryption. It was not used.", false);
            ClientWebSocket socket = new ClientWebSocket();
            try
            {
                socket.Options.KeepAliveInterval = KeepAlive;
                socket.Options.KeepAliveTimeout = KeepAlive;
                using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(_Opening);
                HttpMessageInvoker invoker = new HttpMessageInvoker(await _Http.HandlerAsync(token).ConfigureAwait(false), true);
                await socket.ConnectAsync(address, invoker, limit.Token).ConfigureAwait(false);
                return socket;
            }
            catch (Exception ex)
            {
                socket.Dispose();
                if (ex is WebSocketException || ex is HttpRequestException || (ex is OperationCanceledException && !token.IsCancellationRequested)) throw _Http.Unreachable(ex);
                throw;
            }
        }

        // What still arrives on a socket that Slack is about to close.
        private async Task DrainAsync(ClientWebSocket socket, IChatReceiver receiver, CancellationToken token)
        {
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(_Drain);
            try
            {
                await ReadAsync(socket, receiver, false, limit.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // An event that was not acknowledged comes again on the next socket.
                if (ex is not OperationCanceledException) _Logging.Debug(_Header + "the old socket ended: " + ex.Message);
            }
            finally
            {
                socket.Dispose();
            }
        }

        // True when Slack said that it closes the socket, false when it was closed.
        private async Task<bool> ReadAsync(ClientWebSocket socket, IChatReceiver receiver, bool stopOnNotice, CancellationToken token)
        {
            while (true)
            {
                string? text = await ReadMessageAsync(socket, token).ConfigureAwait(false);
                if (text == null) return false;
                SlackEnvelope? envelope = ChatHttp.Read<SlackEnvelope>(text);
                if (envelope == null) continue;
                if (envelope.Type == "hello")
                {
                    await receiver.OnReadyAsync(token).ConfigureAwait(false);
                    continue;
                }

                if (envelope.Type == "disconnect")
                {
                    if (envelope.Reason == "link_disabled") throw SlackErrors.For("link_disabled", null);
                    if (stopOnNotice) return true;
                    continue;
                }

                ChatIncoming? incoming = envelope.Type == "events_api" ? ToIncoming(envelope.Payload?.Event) : envelope.Type == "interactive" ? ToClick(envelope.Payload) : null;
                if (incoming != null) await receiver.OnEventAsync(incoming, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(envelope.EnvelopeId)) continue;
                byte[] done = JsonSerializer.SerializeToUtf8Bytes(new SlackAcknowledgment { EnvelopeId = envelope.EnvelopeId }, ChatHttp.Json);
                await socket.SendAsync(done, WebSocketMessageType.Text, true, token).ConfigureAwait(false);
            }
        }

        private static async Task<string?> ReadMessageAsync(ClientWebSocket socket, CancellationToken token)
        {
            byte[] buffer = ArrayPool<byte>.Shared.Rent(16384);
            try
            {
                using MemoryStream message = new MemoryStream();
                while (true)
                {
                    ValueWebSocketReceiveResult part = await socket.ReceiveAsync(buffer.AsMemory(), token).ConfigureAwait(false);
                    if (part.MessageType == WebSocketMessageType.Close) return null;
                    if (message.Length + part.Count > _MaxMessageBytes) throw new ChatConnectorException("answer_too_large", "Slack sent a message that is too large.", false);
                    message.Write(buffer, 0, part.Count);
                    if (part.EndOfMessage) return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        // A button that opens an address has no value and is only acknowledged.
        private static ChatIncoming? ToClick(SlackPayload? payload)
        {
            SlackAction? action = payload?.Type == "block_actions" ? payload.Actions?.FirstOrDefault() : null;
            if (String.IsNullOrEmpty(action?.Value) || String.IsNullOrEmpty(action.ActionTs) || String.IsNullOrEmpty(payload!.Channel?.Id) || String.IsNullOrEmpty(payload.Message?.Ts) || String.IsNullOrEmpty(payload.User?.Id)) return null;
            return new ChatIncoming { Kind = ChatEventKindEnum.Action, ChannelId = payload.Channel.Id, MessageId = payload.Message.Ts, AccountId = payload.User.Id, Text = action.Value, ActionId = payload.User.Id + ":" + action.ActionTs };
        }

        private ChatIncoming? ToIncoming(SlackEvent? happened)
        {
            if (happened == null || happened.Channel == null || (happened.Type != "message" && happened.Type != "app_mention")) return null;
            ChatEventKindEnum kind = ChatEventKindEnum.Message;
            SlackEvent message = happened;
            switch (happened.Subtype)
            {
                case null:
                case "file_share":
                case "thread_broadcast":
                case "me_message":
                case "bot_message":
                    break;
                case "message_changed":
                    if (happened.Message == null) return null;
                    kind = ChatEventKindEnum.Edited;
                    message = happened.Message;
                    break;
                case "message_deleted":
                    return happened.DeletedTs == null ? null : new ChatIncoming { Kind = ChatEventKindEnum.Deleted, ChannelId = happened.Channel, MessageId = happened.DeletedTs };
                default:
                    // Joins, topics and the like.
                    return null;
            }

            if (String.IsNullOrEmpty(message.Ts)) return null;
            string text = SlackText.ToPlain(message.Text, _BotUserId, out bool mentioned);
            bool own = String.Equals(message.User, _BotUserId, StringComparison.Ordinal) || (message.BotId != null && String.Equals(message.BotId, _BotId, StringComparison.Ordinal));
            return new ChatIncoming
            {
                Kind = kind,
                ChannelId = happened.Channel,
                ThreadId = message.ThreadTs == message.Ts ? null : message.ThreadTs,
                MessageId = message.Ts,
                IsDirect = happened.ChannelType == "im",
                AccountId = message.User,
                Text = text,
                Mentioned = mentioned || happened.Type == "app_mention",
                HasFiles = message.Files != null && message.Files.Count > 0,
                IsOwn = own,
                IsBot = !own && (message.BotId != null || message.Subtype == "bot_message" || String.IsNullOrEmpty(message.User))
            };
        }
    }
}
