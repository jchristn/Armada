namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Theming;
    using TUIKit;
    using TUIKit.Content;

    /// <summary>Questions and their durable answers in the conversation transcript.</summary>
    public static class AskQuestionCard
    {
        /// <summary>Render the current question of an open set, or every question and answer of a closed one.</summary>
        public static List<StyledText> Lines(ConversationQuestionSet set, AskQuestionDraft draft, bool focused, ArmadaTheme theme, LocalizationService loc, int width)
        {
            int inner = Math.Max(10, width - 4);
            List<StyledText> body = new List<StyledText>();
            bool open = set.State == ConversationQuestionStateEnum.Open;
            string position = open ? Position(set, draft.Step, loc) : "";
            if (position.Length > 0) body.AddRange(AskCardRenderer.Para(position, theme.Muted, inner));
            for (int i = 0; i < set.Questions.Count; i++)
            {
                if (open && i + 1 != draft.Step) continue;
                ConversationQuestion q = set.Questions[i];
                body.AddRange(AskCardRenderer.Para((open ? "" : (i + 1) + ". ") + Title(q), theme.Text, inner));
                ConversationQuestionAnswer? answer = (open ? draft.Answers : set.Answers).FirstOrDefault(a => a.Question == i + 1);
                List<ConversationQuestionOption> options = Options(q, loc);
                for (int j = 0; j < options.Count; j++)
                {
                    string mark = answer?.Choices.Contains(j + 1) == true ? "[x] " : "[ ] ";
                    string label = mark + (j + 1) + ". " + options[j].Label + (q.Recommendation == j + 1 ? " (" + loc.T("recommended") + ")" : "");
                    body.AddRange(AskCardRenderer.Para(label, theme.Text, inner));
                    if (!String.IsNullOrEmpty(options[j].Detail)) body.AddRange(AskCardRenderer.Para(options[j].Detail!, theme.Muted, inner, "  "));
                }
                body.AddRange(AskCardRenderer.Para(loc.T("Other") + ": " + (answer?.Text ?? ""), theme.Muted, inner));
            }
            if (open)
                body.AddRange(AskCardRenderer.Para((focused ? "> " : "") + "Enter " + loc.T("Answer the question") + "   d " + loc.T("Dismiss"), theme.Link, inner));
            return AskCardRenderer.Box(StyledText.From(loc.T("Questions"), theme.Accent), StyledText.From(loc.T(set.State.ToString()), theme.Muted), body, theme.Border, width);
        }

        /// <summary>Where the current question stands in its set; empty for a set of one question.</summary>
        public static string Position(ConversationQuestionSet set, int step, LocalizationService loc)
        {
            return set.Questions.Count > 1 ? loc.T("Question {{number}} of {{total}}", LocalizationArgs.Of("number", step, "total", set.Questions.Count)) : "";
        }

        /// <summary>The question with its header.</summary>
        public static string Title(ConversationQuestion question)
        {
            return (String.IsNullOrEmpty(question.Header) ? "" : question.Header + ": ") + question.Question;
        }

        /// <summary>Options in display order; yes and no use the reader's language.</summary>
        public static List<ConversationQuestionOption> Options(ConversationQuestion question, LocalizationService loc)
        {
            return question.Kind == ConversationQuestionKindEnum.YesNo
                ? new List<ConversationQuestionOption> { new ConversationQuestionOption { Label = loc.T("Yes") }, new ConversationQuestionOption { Label = loc.T("No") } }
                : question.Options;
        }
    }
}
