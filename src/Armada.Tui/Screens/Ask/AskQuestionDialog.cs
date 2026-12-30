namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Tui.Ask;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>Keyboard picker for all questions in one card. Nothing is chosen by default.</summary>
    public static class AskQuestionDialog
    {
        /// <summary>Open the form, retaining all inputs when a submission fails.</summary>
        public static FormModal Open(TuiContext context, AskController ask, ConversationQuestionSet set)
        {
            FormView form = new FormView { WrapLabels = true };
            List<Func<ConversationQuestionAnswer>> read = new List<Func<ConversationQuestionAnswer>>();
            for (int i = 0; i < set.Questions.Count; i++)
            {
                int number = i + 1;
                ConversationQuestion q = set.Questions[i];
                string title = number + ". " + (String.IsNullOrEmpty(q.Header) ? "" : q.Header + ": ") + q.Question;
                List<ConversationQuestionOption> options = AskQuestionCard.Options(q, context.Loc);
                SelectField<int>? single = null;
                List<CheckField> multi = new List<CheckField>();
                if (q.Kind == ConversationQuestionKindEnum.MultiChoice)
                {
                    for (int j = 0; j < options.Count; j++)
                        multi.Add(form.AddField(j == 0 ? title : "", new CheckField(Label(options[j], j + 1, q, context)), options[j].Detail));
                }
                else if (options.Count > 0)
                {
                    single = form.AddField(title, new SelectField<int>());
                    single.ModalHost = context.Modals;
                    single.PickerTitle = title;
                    single.Options = new List<SelectOption<int>> { new SelectOption<int>(0, context.Loc.T("None of them")) };
                    for (int j = 0; j < options.Count; j++) single.Options.Add(new SelectOption<int>(j + 1, Label(options[j], j + 1, q, context), options[j].Detail ?? ""));
                    single.SetValue(0);
                }
                MultilineField text = form.AddField(options.Count == 0 ? title + " - " + context.Loc.T("Other") : context.Loc.T("Other"), new MultilineField { WordWrap = true }, null, 3);
                read.Add(() => new ConversationQuestionAnswer
                {
                    Question = number,
                    Choices = single != null ? (single.Value > 0 ? new List<int> { single.Value } : new List<int>()) : multi.Select((f, n) => f.Value ? n + 1 : 0).Where(n => n > 0).ToList(),
                    Text = text.Value
                });
            }
            FormModal modal = new FormModal("Answer the question", form, context, "Send");
            modal.SubmitAsync = async () =>
            {
                List<ConversationQuestionAnswer> answers;
                try { answers = ConversationQuestionRules.Normalize(set.Questions, read.Select(f => (ConversationQuestionAnswer?)f()).ToList()); }
                catch (ArgumentException) { return "Answer every question with a choice or text (up to 4000 characters)."; }
                return await ask.AnswerQuestionsAsync(set, answers).ConfigureAwait(false);
            };
            context.Modals.Show(modal);
            return modal;
        }

        private static string Label(ConversationQuestionOption option, int number, ConversationQuestion question, TuiContext context)
        {
            return number + ". " + option.Label + (question.Recommendation == number ? " (" + context.Loc.T("recommended") + ")" : "");
        }
    }
}
