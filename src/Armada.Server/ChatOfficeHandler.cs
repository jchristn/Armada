namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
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
        private readonly QuestionAnswerService _QuestionAnswers;

        internal ChatOfficeHandler(DatabaseDriver database, ConversationService conversations, AskTurnCoordinator turns, ChatIntake intake, ChatAnswers answers)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _Answers = answers ?? throw new ArgumentNullException(nameof(answers));
            _Offices = new OfficeService(database);
            _QuestionAnswers = new QuestionAnswerService(database, conversations, turns);
        }

        /// <inheritdoc />
        public async Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(link);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (speaker == null)
            {
                await _Intake.RefuseStrangerAsync(connection, chatEvent, "The account is not linked.", ChatIntake.DailyKey("link", chatEvent), ChatIntake.LinkFirst, token).ConfigureAwait(false);
                return;
            }

            if (!ChatLinkService.MayPost(link, speaker.Person.UserId))
            {
                await _Intake.RefuseStrangerAsync(connection, chatEvent, "The link does not name this person.", ChatIntake.DailyKey("named", chatEvent), ChatIntake.NotNamed, token).ConfigureAwait(false);
                return;
            }

            Employee? executive = await _Offices.ReadConversableAsync(speaker.Caller, link.EmployeeId, token).ConfigureAwait(false);
            if (executive == null)
            {
                await _Intake.RefuseStrangerAsync(connection, chatEvent, "The person may not talk to this executive.", ChatIntake.DailyKey("office", chatEvent), "You are not a member of this office in Armada. Ask its owner or an admin to add you.", token).ConfigureAwait(false);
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
            if (await TakeReplyAsync(connection, link, chatEvent, speaker, executive, content, token).ConfigureAwait(false)) return;
            AskTurnStart start = await SayAsync(link, chatEvent, speaker, executive, Clip(content), token).ConfigureAwait(false);
            if (start.Response == null)
            {
                await _Intake.RefuseAsync(connection, chatEvent, start.Message ?? "Refused.", "refused:" + chatEvent.Id, start.Message ?? "Armada could not take this message.", token).ConfigureAwait(false);
                return;
            }

            await SaidAsync(connection, chatEvent, start.Response.MessageId, token).ConfigureAwait(false);
        }

        // A message of the conversation now, which a turn answers in this thread.
        private async Task SaidAsync(ChatConnection connection, ChatEvent chatEvent, string messageId, CancellationToken token)
        {
            ChatTelemetry.Woke(connection.Provider);
            chatEvent.ConversationMessageId = messageId;
            // The turn may have ended already. From here on its end finds the message, and before here nobody looked.
            await _Database.ChatEvents.UpdateAsync(chatEvent, CancellationToken.None).ConfigureAwait(false);
            await _Answers.AnswerAsync(chatEvent, token).ConfigureAwait(false);
        }

        // A reply in the thread of open questions answers the current one. Nothing of it is said to the executive before the last.
        private async Task<bool> TakeReplyAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker speaker, Employee executive, string content, CancellationToken token)
        {
            ChatThread? thread = await _Database.ChatThreads.ReadAsync(chatEvent.ConnectionId, chatEvent.ChannelId, ChatQuestions.ThreadOf(chatEvent), token).ConfigureAwait(false);
            if (thread?.ConversationId == null || thread.LinkId != link.Id) return false;
            ConversationQuestionSet? set = await _Answers.Questions.FindAsync(thread, token).ConfigureAwait(false);
            Conversation? known = set == null ? null : await _Conversations.GetForPostingAsync(speaker.Caller, thread.ConversationId, token).ConfigureAwait(false);
            // Who may not write in the conversation is told so where every message is refused.
            if (set == null || known == null || known.EmployeeId != executive.Id) return false;
            if (set.State != ConversationQuestionStateEnum.Open && !await _Answers.Questions.IsTooLateAsync(set, thread, chatEvent, token).ConfigureAwait(false)) return false;

            chatEvent.ConversationId = known.Id;
            try
            {
                string word = chatEvent.Text.Trim();
                if (set.State != ConversationQuestionStateEnum.Open) await TellClosedAsync(chatEvent, thread, set, token).ConfigureAwait(false);
                else if (String.Equals(word, ChatQuestions.DismissWord, StringComparison.OrdinalIgnoreCase)) await DismissAsync(chatEvent, thread, set, speaker, token).ConfigureAwait(false);
                else if (await _Turns.RefuseAsync(speaker.Caller, known, token).ConfigureAwait(false) is AskTurnStart refused)
                {
                    // No turn can start now. The question still waits, and its reply can be written again.
                    string why = refused.Message ?? "Armada could not take this message.";
                    await _Intake.RefuseAsync(connection, chatEvent, why, "refused:" + chatEvent.Id, why, token).ConfigureAwait(false);
                }
                else await AnswerAsync(connection, chatEvent, thread, set, speaker, String.Equals(word, ChatQuestions.BackWord, StringComparison.OrdinalIgnoreCase), word, content, token).ConfigureAwait(false);
            }
            catch (ConversationQuestionRefusedException)
            {
                // Somebody closed it in Armada at the same moment.
                await TellClosedAsync(chatEvent, thread, await _Database.ConversationQuestions.ReadAsync(set.TenantId, set.Id, token).ConfigureAwait(false) ?? set, token).ConfigureAwait(false);
            }

            return true;
        }

        private async Task AnswerAsync(ChatConnection connection, ChatEvent chatEvent, ChatThread thread, ConversationQuestionSet set, ChatSpeaker speaker, bool back, string word, string content, CancellationToken token)
        {
            List<ConversationQuestionAnswer> answers;
            using (await _Turns.Queue.LockAsync(set.ConversationId, token).ConfigureAwait(false))
            {
                List<ConversationQuestionAnswer> kept = await _Database.ConversationQuestions.ReadKeptAnswersAsync(set.TenantId, set.Id, token).ConfigureAwait(false);
                int step = ChatQuestions.Current(set, kept);
                int next = back ? ConversationQuestionSteps.Back(set, step) : step;
                answers = kept.Take(next - 1).ToList();
                if (!back)
                {
                    answers.Add(ChatQuestions.Read(set.Questions[step - 1], step, word, content));
                    if (!ConversationQuestionSteps.CanGoOn(set, answers, step))
                    {
                        string why = "This answer is longer than " + ConversationQuestionAnswer.MaxTextLength + " characters, so Armada did not take it. Write a shorter one.";
                        await _Intake.RefuseAsync(connection, chatEvent, "The answer is too long.", "refused:" + chatEvent.Id, why, token).ConfigureAwait(false);
                        return;
                    }

                    next = ConversationQuestionSteps.Next(set, answers, step);
                }

                if (back || !ConversationQuestionSteps.IsLast(set, step))
                {
                    if (!await _Database.ConversationQuestions.TryKeepAnswersAsync(set.TenantId, set.Id, answers, token).ConfigureAwait(false))
                        throw new ConversationQuestionRefusedException(ConversationQuestionRefusedException.ClosedCode, "These questions no longer wait.");
                    await _Answers.Questions.PostAsync(set, thread, next, chatEvent.Id, token).ConfigureAwait(false);
                    return;
                }
            }

            ConversationQuestionAnswerResponse sent = await ClosingAsync(set, () => _QuestionAnswers.AnswerAsync(speaker, set.ConversationId, set.Id, new ConversationQuestionAnswerRequest { Answers = answers }, token)).ConfigureAwait(false);
            await SaidAsync(connection, chatEvent, sent.MessageId, token).ConfigureAwait(false);
        }

        private async Task DismissAsync(ChatEvent chatEvent, ChatThread thread, ConversationQuestionSet set, ChatSpeaker speaker, CancellationToken token)
        {
            await ClosingAsync(set, () => _QuestionAnswers.DismissAsync(speaker, set.ConversationId, set.Id, token)).ConfigureAwait(false);
            await _Answers.Questions.SayDismissedAsync(set, thread, token).ConfigureAwait(false);
        }

        private async Task<T> ClosingAsync<T>(ConversationQuestionSet set, Func<Task<T>> close)
        {
            _Answers.Questions.Closing(set.Id);
            try
            {
                return await close().ConfigureAwait(false);
            }
            catch
            {
                _Answers.Questions.NotClosing(set.Id);
                throw;
            }
        }

        private async Task TellClosedAsync(ChatEvent chatEvent, ChatThread thread, ConversationQuestionSet set, CancellationToken token)
        {
            chatEvent.State = ChatEventStateEnum.Refused;
            chatEvent.Note = "The questions were closed elsewhere before it.";
            await _Answers.Questions.SayClosedAsync(set, thread, token).ConfigureAwait(false);
        }

        private async Task<AskTurnStart> SayAsync(ChatLink link, ChatEvent chatEvent, ChatSpeaker speaker, Employee executive, string content, CancellationToken token)
        {
            string key = ChatQuestions.ThreadOf(chatEvent);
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
    }
}
