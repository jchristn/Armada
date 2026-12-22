namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Server.Ask;
    using SyslogLogging;

    /// <summary>
    /// Needs You in a channel or in direct messages (AG-16.10): each item that waits is a card, which changes when the item does
    /// and says what became of it when it was answered anywhere. A channel shows what the admin that linked it sees, and a direct
    /// conversation what its person sees. A click is answered by <see cref="InboxAnswers"/> as the person who clicked, so it needs
    /// the same rights as in Armada. Thread safe.
    /// </summary>
    internal sealed class ChatCards : IChatMessageHandler, IDisposable
    {
        internal const string OnlyButtons = "A decision is made with the buttons of a card, or in Armada under Needs You. Nothing was done.";
        internal const string NotYours = "Your account in Armada may not answer this, or it is gone. Nothing was done.";
        internal const string Changed = "This card changed since you saw it. Read it again and then answer. Nothing was applied.";
        internal const string KeyPrefix = "card:";
        // At most this many new cards for one channel in any NewCardWindow, however often a pass runs (O-30).
        internal const int MaxNewInWindow = 5;
        internal static readonly TimeSpan NewCardWindow = TimeSpan.FromSeconds(15);
        private const string _Header = "[ChatCards] ";
        private const int _MaxItems = 500;
        // An answer that took longer than this was cut off, and the card asks again if the item still waits.
        private static readonly TimeSpan _Answering = TimeSpan.FromMinutes(2);
        private static readonly List<string> _Kinds = InboxKindCatalog.All.Where(k => k.Tier != InboxTierEnum.Notice).Select(k => k.Name).ToList();
        private readonly DatabaseDriver _Database;
        private readonly InboxService _Inbox;
        private readonly InboxAnswers _Answers;
        private readonly ChatPeopleService _People;
        private readonly ChatOutbox _Outbox;
        private readonly ChatIntake _Intake;
        private readonly Func<string?> _BaseUrl;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Pass = new SemaphoreSlim(1, 1);
        // When each channel's recent new cards were queued; read and written only inside a pass.
        private readonly Dictionary<string, Queue<DateTime>> _Recent = new Dictionary<string, Queue<DateTime>>(StringComparer.Ordinal);

        internal ChatCards(DatabaseDriver database, InboxService inbox, InboxAnswers answers, ChatPeopleService people, ChatOutbox outbox, ChatIntake intake, Func<string?> baseUrl, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
            _Answers = answers ?? throw new ArgumentNullException(nameof(answers));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _BaseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Bring the cards of every Needs You link up to date.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many cards were posted or changed.</returns>
        internal async Task<int> PassAsync(CancellationToken token = default)
        {
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                int changed = 0;
                foreach (ChatConnection connection in await _Database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false))
                {
                    List<ChatLink> links = (await _Database.ChatLinks.EnumerateAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems }, connection.TenantId, connection.Id, null, token).ConfigureAwait(false)).Objects;
                    foreach (ChatLink link in links.Where(l => l.Kind == ChatLinkKindEnum.NeedsYou && l.Enabled && !l.HasOutsidePeople))
                    {
                        try
                        {
                            changed += link.ChannelId == ChatLink.Direct ? await DirectAsync(connection, link, token).ConfigureAwait(false) : await ChannelAsync(link, token).ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _Logging.Warn(_Header + "the cards of " + link.Id + " were not brought up to date: " + ex.Message);
                        }
                    }
                }

                return changed;
            }
            finally
            {
                _Pass.Release();
            }
        }

        /// <inheritdoc />
        public async Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(link);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (speaker == null || !ChatLinkService.MayPost(link, speaker.Person.UserId))
            {
                await _Intake.RefuseStrangerAsync(connection, chatEvent, speaker == null ? "The account is not linked." : "The link does not name this person.", ChatIntake.DailyKey(speaker == null ? "link" : "named", chatEvent),
                    speaker == null ? ChatIntake.LinkFirst : ChatIntake.NotNamed, token).ConfigureAwait(false);
                return;
            }

            // Words are never an answer, whatever they say.
            if (chatEvent.Kind != ChatEventKindEnum.Action)
            {
                await _Intake.RefuseAsync(connection, chatEvent, "Text is no answer.", ChatIntake.DailyKey("buttons", chatEvent), OnlyButtons, token).ConfigureAwait(false);
                return;
            }

            ChatClick? click = ChatClick.Read(chatEvent.Text);
            ChatPost? post = click == null ? null : await _Database.ChatPosts.ReadAsync(link.TenantId, click.PostId, token).ConfigureAwait(false);
            string? refusal = post?.Card == null || post.LinkId != link.Id ? "This card is gone." : await AnswerAsync(connection, link, post, click!, speaker, token).ConfigureAwait(false);
            if (refusal != null) await _Intake.RefuseAsync(connection, chatEvent, refusal, "click:" + chatEvent.Id, refusal, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Pass.Dispose();
        }

        // Null when the answer counts, else what the person is told.
        private async Task<string?> AnswerAsync(ChatConnection connection, ChatLink link, ChatPost post, ChatClick click, ChatSpeaker speaker, CancellationToken token)
        {
            ChatCard card = post.Card!;
            if (!post.CardOpen) return "Nothing is left to answer here. " + card.Outcome;
            if (card.AnsweringUtc != null) return "Somebody answered this a moment ago. The card will say what became of it.";
            if (click.Version != post.CardVersion) return Changed;
            InboxOption? option = Allowed(link, card.Kind).FirstOrDefault(o => o.Name == click.Option);
            if (option == null || card.Options.All(o => o.Name != click.Option)) return "This is decided in Armada, under Needs You." + (card.Url == null ? "" : " " + card.Url);

            // The item may have changed since the last pass drew the card: then the click answers something the person did not
            // see. The card shows the item as it is now and asks again.
            ChatCard? now = await CurrentAsync(link, card, speaker, token).ConfigureAwait(false);
            if (now != null && !Same(card, now))
            {
                post.Card = now;
                post.Text = now.Title;
                await _Outbox.ChangeCardAsync(post, token).ConfigureAwait(false);
                return Changed;
            }

            card.AnsweringUtc = _Time.GetUtcNow().UtcDateTime;
            if (!await _Outbox.ChangeCardAsync(post, token).ConfigureAwait(false)) return "Somebody answered this a moment ago. The card will say what became of it.";
            InboxAnswerResult<InboxAnswer> result;
            try
            {
                result = await _Answers.AnswerAsync(speaker.Caller, card.ItemId, new InboxAnswerRequest { Option = option.Name, SeenUtc = card.SeenUtc }, new AttentionSignals(), token).ConfigureAwait(false);
            }
            catch
            {
                await ReopenAsync(post).ConfigureAwait(false);
                throw;
            }

            if (result.Value != null)
            {
                await SettleAsync(post, Label(option.Name) + ": " + speaker.Name + " in " + connection.Provider + ", " + Stamp(_Time.GetUtcNow().UtcDateTime) + ".", CancellationToken.None).ConfigureAwait(false);
                return null;
            }

            string message = result.StatusCode == 403 || result.StatusCode == 404 ? NotYours : result.Message ?? "Armada refused this answer.";
            bool moved = result.StatusCode == 409 && result.Answered != null && result.Answered.Code != AlreadyAnsweredDetail.StaleCode;
            if (moved) await SettleAsync(post, result.Answered!.ToMessage(null), CancellationToken.None).ConfigureAwait(false);
            else await ReopenAsync(post).ConfigureAwait(false);
            return message;
        }

        // The card of the item as its viewer sees it now, or null when it no longer waits (the answer then says what became of it).
        private async Task<ChatCard?> CurrentAsync(ChatLink link, ChatCard card, ChatSpeaker speaker, CancellationToken token)
        {
            bool channel = link.ChannelId != ChatLink.Direct;
            AuthContext viewer = Viewer(link.TenantId, card.ViewerUserId ?? speaker.Caller.UserId!, channel || speaker.Caller.IsTenantAdmin || speaker.Caller.IsAdmin);
            EnumerationResult<InboxItem> page = await _Inbox.EnumerateAsync(viewer, new EnumerationQuery { MaxResults = _MaxItems }, new[] { card.Kind }, token).ConfigureAwait(false);
            InboxItem? item = page.Objects.FirstOrDefault(i => i.Id == card.ItemId && i.Kind == card.Kind);
            return item == null ? null : await RenderAsync(link, viewer, item, token).ConfigureAwait(false);
        }

        private async Task ReopenAsync(ChatPost post)
        {
            post.Card!.AnsweringUtc = null;
            await _Outbox.ChangeCardAsync(post, CancellationToken.None).ConfigureAwait(false);
        }

        private async Task<int> ChannelAsync(ChatLink link, CancellationToken token)
        {
            UserMaster? admin = link.CreatedByUserId == null ? null : await _Database.Users.ReadAsync(link.TenantId, link.CreatedByUserId, token).ConfigureAwait(false);
            if (!IsAdmin(admin)) admin = (await _Database.Users.EnumerateAsync(link.TenantId, token).ConfigureAwait(false)).Where(IsAdmin).OrderBy(u => u.CreatedUtc).FirstOrDefault();
            return admin == null ? 0 : await SyncAsync(link, link.ChannelId, Viewer(admin.TenantId, admin.Id, true), token).ConfigureAwait(false);
        }

        private async Task<int> DirectAsync(ChatConnection connection, ChatLink link, CancellationToken token)
        {
            int changed = 0;
            EnumerationQuery query = new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems };
            foreach (ChatPerson person in (await _Database.ChatPeople.EnumerateAsync(query, link.TenantId, connection.Id, null, token).ConfigureAwait(false)).Objects)
            {
                if (person.DirectChannelId == null || !ChatLinkService.MayPost(link, person.UserId)) continue;
                ChatSpeaker? speaker = await _People.FindAsync(connection, person.AccountId, token).ConfigureAwait(false);
                if (speaker != null) changed += await SyncAsync(link, person.DirectChannelId, Viewer(link.TenantId, person.UserId, speaker.Caller.IsTenantAdmin || speaker.Caller.IsAdmin), token).ConfigureAwait(false);
            }

            return changed;
        }

        // An admin of the server sees every tenant. A channel belongs to one, so nobody looks here with that right.
        private static AuthContext Viewer(string tenantId, string userId, bool isTenantAdmin)
        {
            return AuthContext.Authenticated(tenantId, userId, false, isTenantAdmin, "Chat");
        }

        private static bool IsAdmin(UserMaster? user)
        {
            return user != null && user.Active && (user.IsTenantAdmin || user.IsAdmin);
        }

        private async Task<int> SyncAsync(ChatLink link, string channelId, AuthContext viewer, CancellationToken token)
        {
            int changed = 0;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            Queue<DateTime> recent = Recent(link.Id + ":" + channelId, now);
            List<ChatPost> open = await _Database.ChatPosts.EnumerateOpenCardsAsync(link.Id, channelId, _MaxItems, token).ConfigureAwait(false);
            EnumerationResult<InboxItem> page = await _Inbox.EnumerateAsync(viewer, new EnumerationQuery { MaxResults = _MaxItems }, _Kinds, token).ConfigureAwait(false);
            foreach (InboxItem item in page.Objects)
            {
                ChatPost? post = open.FirstOrDefault(p => p.ItemId == item.Id && p.Card!.Kind == item.Kind);
                ChatCard fresh = await RenderAsync(link, viewer, item, token).ConfigureAwait(false);
                if (post != null)
                {
                    if (post.Card!.AnsweringUtc != null && now - post.Card.AnsweringUtc < _Answering || Same(post.Card, fresh)) continue;
                    post.Card = fresh;
                    post.Text = fresh.Title;
                    if (await _Outbox.ChangeCardAsync(post, token).ConfigureAwait(false)) changed++;
                    continue;
                }

                // What waited before the link is in Armada already, and a channel is not filled with it.
                if (recent.Count >= MaxNewInWindow || (item.WaitingSinceUtc != null && item.WaitingSinceUtc < link.CreatedUtc)) continue;
                int before = await _Database.ChatPosts.CountCardsAsync(link.Id, channelId, item.Id, token).ConfigureAwait(false);
                bool queued = await _Outbox.QueueCardAsync(new ChatPost
                {
                    TenantId = link.TenantId, ConnectionId = link.ConnectionId, LinkId = link.Id, ChannelId = channelId, SourceKey = KeyPrefix + link.Id + ":" + channelId + ":" + item.Id + ":" + before.ToString(CultureInfo.InvariantCulture),
                    Text = fresh.Title, ItemId = item.Id, Card = fresh, CardVersion = 1, CardOpen = true, LineageId = null
                }, token).ConfigureAwait(false);
                if (!queued) continue;
                recent.Enqueue(now);
                changed++;
            }

            List<ChatPost> left = open.Where(p => page.Objects.All(i => i.Id != p.ItemId || i.Kind != p.Card!.Kind)).ToList();
            if (left.Count == 0) return changed;
            // What its viewer put aside still waits. Beyond a full page nothing is concluded from what is missing.
            List<InboxItem> aside = (await _Inbox.EnumerateAsync(viewer, new EnumerationQuery { MaxResults = _MaxItems, Status = nameof(InboxStatusEnum.Snoozed) }, token).ConfigureAwait(false)).Objects;
            bool whole = page.TotalRecords <= page.Objects.Count;
            foreach (ChatPost post in left.Where(p => aside.All(i => i.Id != p.ItemId || i.Kind != p.Card!.Kind)))
            {
                if (post.Card!.AnsweringUtc != null && now - post.Card.AnsweringUtc < _Answering) continue;
                InboxAnswerResult<InboxItemDetail> read = await _Answers.ReadAsync(viewer, post.ItemId!, token).ConfigureAwait(false);
                AlreadyAnsweredDetail? given = read.Answered ?? read.Value?.Answered;
                if (!whole && given == null && read.Value?.Kind == post.Card.Kind) continue;
                string outcome = given != null ? given.ToMessage(null) : read.StatusCode == 404 ? "This is not there any more." : "It no longer waits for an answer.";
                if (await SettleAsync(post, outcome, token).ConfigureAwait(false)) changed++;
            }

            return changed;
        }

        // The new cards of a channel still inside the window. Channels with none are forgotten.
        private Queue<DateTime> Recent(string key, DateTime now)
        {
            foreach (string stale in _Recent.Where(p => p.Value.Count == 0 || now - p.Value.Last() >= NewCardWindow).Select(p => p.Key).ToList())
                _Recent.Remove(stale);
            if (!_Recent.TryGetValue(key, out Queue<DateTime>? recent))
            {
                recent = new Queue<DateTime>();
                _Recent[key] = recent;
            }

            while (recent.Count > 0 && now - recent.Peek() >= NewCardWindow) recent.Dequeue();
            return recent;
        }

        private async Task<bool> SettleAsync(ChatPost post, string outcome, CancellationToken token)
        {
            post.CardOpen = false;
            post.Card!.AnsweringUtc = null;
            post.Card.Options.Clear();
            post.Card.Outcome = await _Outbox.CleanAsync(post.TenantId, outcome, token).ConfigureAwait(false);
            return await _Outbox.ChangeCardAsync(post, token).ConfigureAwait(false);
        }

        private async Task<ChatCard> RenderAsync(ChatLink link, AuthContext viewer, InboxItem item, CancellationToken token)
        {
            ChatCard card = new ChatCard
            {
                ItemId = item.Id, Kind = item.Kind, ViewerUserId = viewer.UserId, SeenUtc = item.WaitingSinceUtc, Url = UrlOf(item), Title = await _Outbox.CleanAsync(link.TenantId, item.Title, token).ConfigureAwait(false),
                Options = Allowed(link, item.Kind).Where(o => item.Options.Count == 0 || item.Options.Contains(o.Name)).Select(o => new ChatCardOption { Name = o.Name, Label = Label(o.Name) }).ToList()
            };
            if (link.Show == ChatShowEnum.Full && !String.IsNullOrWhiteSpace(item.Detail)) card.Detail = await _Outbox.CleanAsync(link.TenantId, item.Detail, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(item.AskedBy)) card.Facts.Add("Asked by " + item.AskedBy + " (agent)");
            if (!String.IsNullOrWhiteSpace(item.Waits)) card.Facts.Add(await _Outbox.CleanAsync(link.TenantId, item.Waits, token).ConfigureAwait(false));
            if (item.ExpiresUtc != null) card.Facts.Add("Until " + Stamp(item.ExpiresUtc.Value));
            if (card.Options.Count == 0) card.Facts.Add(card.Url == null ? "Answer it in Armada, under Needs You." : "Answer it in Armada.");
            card.Basis = await BasisAsync(link, item, token).ConfigureAwait(false);
            return card;
        }

        // What a proposal would do is its arguments, and its summary may not say all of them.
        private async Task<string?> BasisAsync(ChatLink link, InboxItem item, CancellationToken token)
        {
            if (item.Kind != InboxItemKinds.Proposal) return null;
            Proposal? proposal = await _Database.Proposals.ReadAsync(link.TenantId, item.Id, token).ConfigureAwait(false);
            if (proposal == null) return null;
            byte[] hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(proposal.ToolName + "\n" + proposal.ArgumentsText));
            return Convert.ToHexString(hash, 0, 8);
        }

        private static List<InboxOption> Allowed(ChatLink link, string kind)
        {
            InboxKind? found = link.AnswerKinds.Contains(kind) ? InboxKindCatalog.Find(kind) : null;
            return found == null ? new List<InboxOption>() : InboxKindCatalog.ForChat(found);
        }

        private string? UrlOf(InboxItem item)
        {
            string? address = _BaseUrl();
            return String.IsNullOrWhiteSpace(address) ? null : address.TrimEnd('/') + "/dashboard" + (item.Href.StartsWith('/') ? item.Href : "/inbox?item=" + Uri.EscapeDataString(item.Id));
        }

        private static bool Same(ChatCard shown, ChatCard fresh)
        {
            return shown.AnsweringUtc == null && shown.Title == fresh.Title && shown.Detail == fresh.Detail && shown.Url == fresh.Url && shown.SeenUtc == fresh.SeenUtc && shown.Basis == fresh.Basis && shown.Facts.SequenceEqual(fresh.Facts)
                && shown.Options.Select(o => o.Name).SequenceEqual(fresh.Options.Select(o => o.Name));
        }

        private static string Label(string option)
        {
            if (option == "cancel") return "Cancel the work";
            string words = option.Replace('_', ' ');
            return Char.ToUpperInvariant(words[0]) + words.Substring(1);
        }

        private static string Stamp(DateTime utc)
        {
            return utc.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
        }
    }
}
