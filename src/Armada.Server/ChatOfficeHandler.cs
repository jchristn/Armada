namespace Armada.Server
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Chat;
    using Armada.Server.Ask;

    /// <summary>
    /// A message in the channel of an executive's office (AG-16.5). What a linked person writes is said to the executive by that
    /// person, with that person's rights and no others: a thread is a conversation, shared in the office when it is in a
    /// channel and private when it is a direct message. Anybody else starts nothing and is told once a day how to link.
    /// </summary>
    internal sealed class ChatOfficeHandler : IChatMessageHandler
    {
        /// <summary>
        /// What somebody from outside is told.
        /// </summary>
        internal const string LinkFirst = "I do not know who you are in Armada, so I did not act on this. To link your account, open Armada, go to your account page, choose Link a chat account, and send me the code in a direct message.";

        /// <summary>
        /// What a linked person is told whom the channel's link does not name.
        /// </summary>
        internal const string NotNamed = "Only the people that an admin named may give work in this channel. Ask an admin to add you to its link in Armada.";

        /// <summary>
        /// What somebody is told who writes in the thread of a conversation that the office does not show them.
        /// </summary>
        internal const string NotYourThread = "This thread is a conversation that Armada does not show you. Start a new thread in this channel, or ask the owner of the office to add you.";

        /// <summary>
        /// What is said about files.
        /// </summary>
        internal const string NoFiles = "Armada does not read files from a chat. Attach them in Armada, or paste the text here.";

        private const int _MaxContent = 32000;
        private const int _MaxOpening = 2000;
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly AskTurnCoordinator _Turns;
        private readonly OfficeService _Offices;
        private readonly ChatIntake _Intake;
        private readonly ChatAnswers _Answers;

        internal ChatOfficeHandler(DatabaseDriver database, ConversationService conversations, AskTurnCoordinator turns, ChatIntake intake, ChatAnswers answers)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _Answers = answers ?? throw new ArgumentNullException(nameof(answers));
            _Offices = new OfficeService(database);
        }

        /// <inheritdoc />
        public async Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(link);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (speaker == null)
            {
                await RefuseAsync(connection, chatEvent, "The account is not linked.", ChatIntake.DailyKey("link", chatEvent), LinkFirst, token).ConfigureAwait(false);
                return;
            }

            if (!ChatLinkService.MayPost(link, speaker.Person.UserId))
            {
                await RefuseAsync(connection, chatEvent, "The link does not name this person.", ChatIntake.DailyKey("named", chatEvent), NotNamed, token).ConfigureAwait(false);
                return;
            }

            Employee? executive = await _Offices.ReadConversableAsync(speaker.Caller, link.EmployeeId, token).ConfigureAwait(false);
            if (executive == null)
            {
                await RefuseAsync(connection, chatEvent, "The person may not talk to this executive.", ChatIntake.DailyKey("office", chatEvent), "You are not a member of this office in Armada. Ask its owner or an admin to add you.", token).ConfigureAwait(false);
                return;
            }

            if (chatEvent.HasFiles) await _Intake.ReplyAsync(connection, chatEvent, "files:" + chatEvent.Id, NoFiles, token).ConfigureAwait(false);
            if (chatEvent.Text.Length == 0)
            {
                chatEvent.State = ChatEventStateEnum.Ignored;
                chatEvent.Note = "It has no text.";
                return;
            }

            string content = chatEvent.HasFiles ? chatEvent.Text + "\n\n(The message came with files that Armada did not read.)" : chatEvent.Text;
            AskTurnStart start = await SayAsync(link, chatEvent, speaker, executive, Clip(content), token).ConfigureAwait(false);
            if (start.Response == null)
            {
                await RefuseAsync(connection, chatEvent, start.Message ?? "Refused.", "refused:" + chatEvent.Id, start.Message ?? "Armada could not take this message.", token).ConfigureAwait(false);
                return;
            }

            ChatTelemetry.Woke(connection.Provider);
            chatEvent.ConversationMessageId = start.Response.MessageId;
            // The turn may have ended already. From here on its end finds the message, and before here nobody looked.
            await _Database.ChatEvents.UpdateAsync(chatEvent, CancellationToken.None).ConfigureAwait(false);
            await _Answers.AnswerAsync(chatEvent, token).ConfigureAwait(false);
        }

        private async Task<AskTurnStart> SayAsync(ChatLink link, ChatEvent chatEvent, ChatSpeaker speaker, Employee executive, string content, CancellationToken token)
        {
            string key = chatEvent.ThreadId ?? (chatEvent.IsDirect ? ChatLink.Direct : chatEvent.MessageId);
            ChatThread? thread = await _Database.ChatThreads.ReadAsync(chatEvent.ConnectionId, chatEvent.ChannelId, key, token).ConfigureAwait(false);
            if (thread?.ConversationId != null && thread.LinkId == link.Id)
            {
                chatEvent.ConversationId = thread.ConversationId;
                Conversation? known = await _Conversations.GetForPostingAsync(speaker.Caller, thread.ConversationId, token).ConfigureAwait(false);
                if (known != null && known.EmployeeId == executive.Id) return await _Turns.SendMessageAsync(speaker.Caller, known.Id, new ConversationMessageSendRequest { Content = content }, token).ConfigureAwait(false);
                // To begin again here would cut the conversation off for the people who are in it.
                Conversation? others = known != null ? null : await _Conversations.ReadConversationInternalAsync(thread.ConversationId, token).ConfigureAwait(false);
                if (others != null && others.Shared && others.EmployeeId == executive.Id) return new AskTurnStart(403, null, NotYourThread);
            }

            // It was deleted, is another person's private one, or the channel belongs to another office now: the thread begins again.
            if (thread != null) await _Database.ChatThreads.DeleteAsync(thread.Id, token).ConfigureAwait(false);
            Conversation conversation = await _Conversations.CreateConversationAsync(speaker.Caller, new ConversationCreateRequest { EmployeeId = executive.Id, Shared = !chatEvent.IsDirect }, token).ConfigureAwait(false);
            await _Database.ChatThreads.CreateAsync(new ChatThread { TenantId = link.TenantId, ConnectionId = link.ConnectionId, LinkId = link.Id, ChannelId = chatEvent.ChannelId, ThreadId = key, ConversationId = conversation.Id }, token).ConfigureAwait(false);
            chatEvent.ConversationId = conversation.Id;
            content = await WithOpeningAsync(chatEvent, content, token).ConfigureAwait(false);
            return await _Turns.SendMessageAsync(speaker.Caller, conversation.Id, new ConversationMessageSendRequest { Content = content }, token).ConfigureAwait(false);
        }

        // An employee wrote first, and this answers it. The new conversation has to know what was said.
        private async Task<string> WithOpeningAsync(ChatEvent chatEvent, string content, CancellationToken token)
        {
            ChatPost? opening = chatEvent.ThreadId == null ? null : await _Database.ChatPosts.ReadByMessageAsync(chatEvent.ConnectionId, chatEvent.ChannelId, chatEvent.ThreadId, token).ConfigureAwait(false);
            if (opening == null) return content;
            string said = opening.Text.Length <= _MaxOpening ? opening.Text : opening.Text.Substring(0, _MaxOpening) + "...";
            return Clip("(This answers what " + (opening.AuthorName ?? "Armada") + " posted in the channel:)\n" + String.Join("\n", said.Split('\n').Select(line => "> " + line)) + "\n\n" + content);
        }

        private static string Clip(string content)
        {
            return content.Length <= _MaxContent ? content : content.Substring(0, _MaxContent);
        }

        private async Task RefuseAsync(ChatConnection connection, ChatEvent chatEvent, string note, string key, string answer, CancellationToken token)
        {
            chatEvent.State = ChatEventStateEnum.Refused;
            chatEvent.Note = note;
            await _Intake.ReplyAsync(connection, chatEvent, key, answer, token).ConfigureAwait(false);
        }
    }
}
