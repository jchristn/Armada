namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Theming;
    using TUIKit;
    using TUIKit.Content;

    /// <summary>Questions and their durable answers in the conversation transcript.</summary>
    public static class AskQuestionCard
    {
        /// <summary>Render a question set, including its read-only closed states.</summary>
        public static List<StyledText> Lines(ConversationQuestionSet set, bool focused, ArmadaTheme theme, LocalizationService loc, int width)
        {
            int inner = Math.Max(10, width - 4);
            List<StyledText> body = new List<StyledText>();
            for (int i = 0; i < set.Questions.Count; i++)
            {
                ConversationQuestion q = set.Questions[i];
                body.AddRange(AskCardRenderer.Para((i + 1) + ". " + (String.IsNullOrEmpty(q.Header) ? "" : q.Header + ": ") + q.Question, theme.Text, inner));
                ConversationQuestionAnswer? answer = set.Answers.FirstOrDefault(a => a.Question == i + 1);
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
            if (set.State == ConversationQuestionStateEnum.Open)
                body.AddRange(AskCardRenderer.Para((focused ? "> " : "") + "Enter " + loc.T("Answer the question") + "   d " + loc.T("Dismiss"), theme.Link, inner));
            return AskCardRenderer.Box(StyledText.From(loc.T("Questions"), theme.Accent), StyledText.From(loc.T(set.State.ToString()), theme.Muted), body, theme.Border, width);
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
