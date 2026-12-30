namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>Answer or dismiss a question set without reading standard input.</summary>
    public class QuestionAnswerCommand : BaseCommand<QuestionAnswerSettings>
    {
        /// <summary>Whether this command dismisses instead of answering.</summary>
        protected virtual bool Dismiss => false;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, QuestionAnswerSettings settings, CancellationToken cancellationToken)
        {
            if (Dismiss && (settings.Options.Length > 0 || settings.Text.Length > 0)) throw new ArgumentException("Dismiss takes no --option or --text.");
            List<ConversationQuestionAnswer> answers = Dismiss ? new List<ConversationQuestionAnswer>() : QuestionPrompt.Parse(settings.Options, settings.Text);
            string? conversation = settings.Conversation;
            if (String.IsNullOrWhiteSpace(conversation))
            {
                InboxItemDetail? item = await GetAsync<InboxItemDetail>("/api/v1/inbox/" + Uri.EscapeDataString(settings.Id.Trim())).ConfigureAwait(false);
                conversation = item?.QuestionSet?.ConversationId;
                if (String.IsNullOrEmpty(conversation)) throw new ArgumentException("Question not found in Needs You. Supply --conversation with its conversation ID.");
            }
            string path = "/api/v1/conversations/" + Uri.EscapeDataString(conversation.Trim()) + "/questions/" + Uri.EscapeDataString(settings.Id.Trim());
            if (Dismiss)
            {
                ConversationQuestionSet? result = await PostAsync<ConversationQuestionSet>(path + "/dismiss", new object()).ConfigureAwait(false);
                if (result == null) return 1;
                if (IsJsonMode(settings)) WriteResponseJson(result);
                else AnsiConsole.WriteLine("Dismissed.");
            }
            else
            {
                ConversationQuestionAnswerResponse? result = await PostAsync<ConversationQuestionAnswerResponse>(path + "/answer", new ConversationQuestionAnswerRequest { Answers = answers }).ConfigureAwait(false);
                if (result == null) return 1;
                if (IsJsonMode(settings)) WriteResponseJson(result);
                else AnsiConsole.WriteLine("Answered.");
            }
            return 0;
        }
    }
}
