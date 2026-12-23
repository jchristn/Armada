namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// A person's answer to an escalation, and passing it up. UI-thread only.
    /// </summary>
    public class EscalationDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public EscalationDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Answer an escalation: one of its options, words of one's own, or both.
        /// </summary>
        /// <param name="escalation">Open escalation.</param>
        /// <param name="done">Called after it was answered, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="escalation"/> is null.</exception>
        public FormModal Answer(Escalation escalation, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            FormView form = new FormView();
            SelectField<string>? option = null;
            if (escalation.Options.Count > 0)
            {
                option = form.AddField("Choice", new SelectField<string>());
                option.ModalHost = _Context.Modals;
                option.PickerTitle = "Choice";
                option.PickerWidthScale = 1.5;
                option.Options = escalation.Options.Select((o, i) => new SelectOption<string>(Number(i + 1), OptionText(escalation, i), o.Detail ?? ""))
                    .Concat(new[] { new SelectOption<string>("", _Context.Loc.T("None of them")) }).ToList();
                option.SetValue(escalation.Recommendation.HasValue ? Number(escalation.Recommendation.Value) : Number(1));
            }

            MultilineField words = form.AddField(option == null ? "Answer" : "In your words (optional)", new MultilineField(), null, 4);
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Answer the question", form, _Context, "Give Answer")
            {
                Intro = FeedbackText.EscalationSign + " " + LongText.Start(escalation.Question, 400)
            };
            modal.SubmitAsync = async () =>
            {
                bool chosen = option != null && !String.IsNullOrEmpty(option.Value);
                if (!chosen && String.IsNullOrWhiteSpace(words.Value)) return option == null ? "Write an answer." : "Choose an option, or write an answer.";
                EscalationAnswerRequest request = new EscalationAnswerRequest
                {
                    Option = chosen ? Int32.Parse(option!.Value!, CultureInfo.InvariantCulture) : null,
                    Answer = String.IsNullOrWhiteSpace(words.Value) ? null : words.Value.Trim()
                };
                await _Context.Client.Escalations.AnswerAsync(escalation.Id, request).ConfigureAwait(false);
                return null;
            };
            // The card said whether work waits for the answer (InboxService: a blocking question about a mission).
            bool workWaits = escalation.Blocking && escalation.MissionId != null;
            _Context.Modals.Show(modal, result => Told(result, workWaits ? "Answered. The work that waited goes on." : "Answered.", done));
            return modal;
        }

        /// <summary>
        /// Pass an escalation that an employee holds to the next level.
        /// </summary>
        /// <param name="escalation">Open escalation held by an employee.</param>
        /// <param name="done">Called after it was passed up, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="escalation"/> is null.</exception>
        public FormModal PassUp(Escalation escalation, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            FormView form = new FormView();
            MultilineField reason = form.AddField("Reason", new MultilineField(), null, 3);
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Pass it up", form, _Context, "Pass Up")
            {
                Intro = _Context.Loc.T("{{name}} no longer has to answer. The question goes to the next level.", LocalizationArgs.Of("name", FeedbackText.Holder(_Context, escalation.HolderEmployeeId)))
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(reason.Value)) return "Say why. Whoever answers next reads it.";
                await _Context.Client.Escalations.PassUpAsync(escalation.Id, new EscalationPassUpRequest { Reason = reason.Value.Trim() }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result => Told(result, "Passed up.", done));
            return modal;
        }

        /// <summary>
        /// An option with its number, marked when the one who asks recommends it.
        /// </summary>
        /// <param name="escalation">Escalation.</param>
        /// <param name="index">Index of the option, from 0.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="escalation"/> is null.</exception>
        public string OptionText(Escalation escalation, int index)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            string text = Number(index + 1) + ". " + escalation.Options[index].Label;
            return escalation.Recommendation == index + 1 ? text + " (" + _Context.Loc.T("recommended") + ")" : text;
        }

        #endregion

        #region Private-Methods

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private void Told(object? result, string toast, Action? done)
        {
            if (!(result is bool ok) || !ok) return;
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, toast);
            done?.Invoke();
        }

        #endregion
    }
}
