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

    /// <summary>Keyboard picker for the current question of a set. Nothing is chosen by default.</summary>
    public static class AskQuestionDialog
    {
        /// <summary>
        /// Open the form at the current question. Every edit is kept in the controller, so closing the form loses nothing.
        /// </summary>
        public static FormModal Open(TuiContext context, AskController ask, ConversationQuestionSet set)
        {
            AskQuestionDraft draft = ask.QuestionDraft(set);
            int step = draft.Step;
            ConversationQuestion q = set.Questions[step - 1];
            ConversationQuestionAnswer? kept = draft.Answers.FirstOrDefault(a => a.Question == step);
            string title = AskQuestionCard.Title(q);
            List<ConversationQuestionOption> options = AskQuestionCard.Options(q, context.Loc);
            FormView form = new FormView { WrapLabels = true };
            SelectField<int>? single = null;
            List<CheckField> multi = new List<CheckField>();
            if (q.Kind == ConversationQuestionKindEnum.MultiChoice)
            {
                for (int j = 0; j < options.Count; j++)
                    multi.Add(form.AddField(j == 0 ? title : "", new CheckField(Label(options[j], j + 1, q, context), kept?.Choices.Contains(j + 1) == true), options[j].Detail));
            }
            else if (options.Count > 0)
            {
                single = form.AddField(title, new SelectField<int>());
                single.ModalHost = context.Modals;
                single.PickerTitle = title;
                single.Options = new List<SelectOption<int>> { new SelectOption<int>(0, context.Loc.T("None of them")) };
                for (int j = 0; j < options.Count; j++) single.Options.Add(new SelectOption<int>(j + 1, Label(options[j], j + 1, q, context), options[j].Detail ?? ""));
                single.SetValue(kept?.Choices.FirstOrDefault() ?? 0);
            }

            MultilineField text = form.AddField(options.Count == 0 ? title + " - " + context.Loc.T("Other") : context.Loc.T("Other"), new MultilineField(kept?.Text ?? "") { WordWrap = true }, null, 3);
            Func<ConversationQuestionAnswer> read = () => new ConversationQuestionAnswer
            {
                Question = step,
                Choices = single != null ? (single.Value > 0 ? new List<int> { single.Value } : new List<int>()) : multi.Select((f, n) => f.Value ? n + 1 : 0).Where(n => n > 0).ToList(),
                Text = text.Value
            };
            Action keep = () =>
            {
                ask.KeepQuestionAnswer(set, read());
                form.MarkClean();
            };
            if (single != null) single.ValueChanged += (s, e) => keep();
            foreach (CheckField check in multi) check.ValueChanged += (s, e) => keep();
            text.Changed += (s, e) => keep();

            bool last = ConversationQuestionSteps.IsLast(set, step);
            FormModal modal = new FormModal("Answer the question", form, context, last ? "Send" : "Next") { Intro = AskQuestionCard.Position(set, step, context.Loc) };
            modal.FooterHint = " Ctrl+S " + context.Loc.T(last ? "Send" : "Next") + "  Tab " + context.Loc.T("Next field") + "  Esc " + context.Loc.T("Cancel") + " ";

            // The next form opens before this one closes, so that a key typed ahead never reaches the card below.
            Func<bool, string?> move = forward =>
            {
                string? error = ask.StepQuestions(set, read(), forward);
                if (error == null) Open(context, ask, set);
                return error;
            };
            if (last) modal.SubmitAsync = () => ask.AnswerQuestionsAsync(set, read());
            else modal.Submit = () => move(true);
            if (step > ConversationQuestionSteps.Start()) modal.AddBack(() => move(false));
            context.Modals.Show(modal);
            return modal;
        }

        private static string Label(ConversationQuestionOption option, int number, ConversationQuestion question, TuiContext context)
        {
            return number + ". " + option.Label + (question.Recommendation == number ? " (" + context.Loc.T("recommended") + ")" : "");
        }
    }
}
