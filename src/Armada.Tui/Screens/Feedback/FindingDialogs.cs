namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What a person does about a finding and the dispute over it: say what became of it, check the answer, open it again,
    /// and decide. UI-thread only.
    /// </summary>
    public class FindingDialogs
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
        public FindingDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say what became of a finding.
        /// </summary>
        /// <param name="finding">Finding that waits for an answer.</param>
        /// <param name="done">Called after it was recorded, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="finding"/> is null.</exception>
        public FormModal Answer(Finding finding, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(finding);
            FormView form = new FormView();
            SelectField<FindingDispositionEnum> outcome = form.AddField("Outcome", new SelectField<FindingDispositionEnum>());
            outcome.ModalHost = _Context.Modals;
            outcome.PickerTitle = "Outcome";
            outcome.Options = Enum.GetValues<FindingDispositionEnum>().Select(d => new SelectOption<FindingDispositionEnum>(d, _Context.Loc.T(FeedbackText.Disposition(d)), _Context.Loc.T(Meaning(d)))).ToList();
            outcome.SetValue(FindingDispositionEnum.Fixed);
            InputField commit = form.AddField("Commit that fixes it", new InputField());
            InputField objective = form.AddField("Objective it moves to (optional)", new InputField { Placeholder = "obj_...", Visible = false });
            InputField duplicate = form.AddField("Finding it repeats", new InputField { Placeholder = "fnd_...", Visible = false });
            MultilineField reason = form.AddField("Reason", new MultilineField(), null, 3);
            outcome.ValueChanged += (s, e) =>
            {
                commit.Visible = outcome.Value == FindingDispositionEnum.Fixed;
                objective.Visible = outcome.Value == FindingDispositionEnum.Deferred;
                duplicate.Visible = outcome.Value == FindingDispositionEnum.Duplicate;
            };
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Answer the finding", form, _Context, "Record")
            {
                Intro = FeedbackText.FindingSign + " " + LongText.Start(finding.Scenario)
            };
            modal.SubmitAsync = async () =>
            {
                FindingDispositionEnum chosen = outcome.Value;
                if (chosen == FindingDispositionEnum.Fixed && finding.SubjectKind == FindingSubjectKindEnum.Change && String.IsNullOrWhiteSpace(commit.Value)) return "Enter the commit that fixes it.";
                if (chosen == FindingDispositionEnum.Duplicate && String.IsNullOrWhiteSpace(duplicate.Value)) return "Enter the ID of the finding it repeats.";
                if (chosen != FindingDispositionEnum.Fixed && String.IsNullOrWhiteSpace(reason.Value)) return "Say why. The reviewer reads it.";
                FindingDisposeRequest request = new FindingDisposeRequest
                {
                    Disposition = chosen,
                    Reason = Blank(reason.Value),
                    CommitHash = chosen == FindingDispositionEnum.Fixed ? Blank(commit.Value) : null,
                    ObjectiveId = chosen == FindingDispositionEnum.Deferred ? Blank(objective.Value) : null,
                    DuplicateOfFindingId = chosen == FindingDispositionEnum.Duplicate ? Blank(duplicate.Value) : null
                };
                await _Context.Client.Findings.DisposeAsync(finding.Id, request).ConfigureAwait(false);
                return null;
            };
            return Show(modal, "The outcome is recorded. The reviewer checks it.", done);
        }

        /// <summary>
        /// Say that an answer holds.
        /// </summary>
        /// <param name="finding">Finding with an answer.</param>
        /// <param name="done">Called after it was recorded, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="finding"/> is null.</exception>
        public FormModal Verify(Finding finding, Action? done = null)
        {
            return Check(finding, "Accept the answer", "Accept", "How you know (optional)", false,
                evidence => _Context.Client.Findings.VerifyAsync(finding.Id, new FindingVerifyRequest { Evidence = evidence }), "The finding is settled.", done);
        }

        /// <summary>
        /// Say that an answer does not hold.
        /// </summary>
        /// <param name="finding">Finding with an answer.</param>
        /// <param name="done">Called after it was recorded, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="finding"/> is null.</exception>
        public FormModal Reopen(Finding finding, Action? done = null)
        {
            return Check(finding, "Do not accept the answer", "Send Back", "What is still wrong", true,
                evidence => _Context.Client.Findings.ReopenAsync(finding.Id, new FindingVerifyRequest { Evidence = evidence }), "The finding needs another answer.", done);
        }

        /// <summary>
        /// Decide a dispute.
        /// </summary>
        /// <param name="disputeId">Dispute id, which is the finding's.</param>
        /// <param name="subject">What is argued over.</param>
        /// <param name="done">Called after it was decided, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="disputeId"/> is null.</exception>
        public FormModal Decide(string disputeId, string subject, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(disputeId);
            FormView form = new FormView();
            SelectField<string> decision = form.AddField("Decision", new SelectField<string>());
            decision.ModalHost = _Context.Modals;
            decision.PickerTitle = "Decision";
            decision.Placeholder = "Choose";
            List<DisputeDecisionEnum> choices = new List<DisputeDecisionEnum> { DisputeDecisionEnum.Uphold, DisputeDecisionEnum.Overrule, DisputeDecisionEnum.AmendPlan, DisputeDecisionEnum.AmendSpecification };
            decision.Options = choices.Select(d => new SelectOption<string>(d.ToString(), _Context.Loc.T(FeedbackText.Decision(d)), _Context.Loc.T(Meaning(d)))).ToList();
            MultilineField reason = form.AddField("Reason", new MultilineField(), "Both employees read it.", 4);
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Decide the dispute", form, _Context, "Decide")
            {
                Intro = FeedbackText.DisputeSign + " " + LongText.Start(subject)
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrEmpty(decision.Value)) return "Choose a decision.";
                if (String.IsNullOrWhiteSpace(reason.Value)) return "Say why. Both employees read it.";
                await _Context.Client.Disputes.DecideAsync(disputeId, new DisputeDecisionRequest { Decision = Enum.Parse<DisputeDecisionEnum>(decision.Value), Reason = reason.Value.Trim() }).ConfigureAwait(false);
                return null;
            };
            return Show(modal, "The dispute is decided. Both employees are told.", done);
        }

        #endregion

        #region Private-Methods

        private static string Meaning(DisputeDecisionEnum decision)
        {
            switch (decision)
            {
                case DisputeDecisionEnum.Uphold: return "It must be fixed. The work goes back for one more round.";
                case DisputeDecisionEnum.Overrule: return "It is closed, and the review runs again.";
                case DisputeDecisionEnum.AmendPlan: return "Neither side is right. The planner changes the plan.";
                default: return "Neither side is right. What was asked for changes.";
            }
        }

        private static string Meaning(FindingDispositionEnum outcome)
        {
            switch (outcome)
            {
                case FindingDispositionEnum.Fixed: return "It was right, and the fix is committed.";
                case FindingDispositionEnum.Rejected: return "It is wrong. Say why.";
                case FindingDispositionEnum.Deferred: return "It is right and belongs to later work. The backlog keeps it.";
                default: return "Another finding says the same.";
            }
        }

        private static string? Blank(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private FormModal Check(Finding finding, string title, string submit, string label, bool required, Func<string?, Task<Finding?>> send, string toast, Action? done)
        {
            ArgumentNullException.ThrowIfNull(finding);
            FormView form = new FormView();
            MultilineField evidence = form.AddField(label, new MultilineField(), null, 4);
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal(title, form, _Context, submit)
            {
                Intro = FeedbackText.FindingSign + " " + LongText.Start(finding.Scenario)
            };
            modal.SubmitAsync = async () =>
            {
                if (required && String.IsNullOrWhiteSpace(evidence.Value)) return "Say what is still wrong.";
                await send(Blank(evidence.Value)).ConfigureAwait(false);
                return null;
            };
            return Show(modal, toast, done);
        }

        private FormModal Show(FormModal modal, string toast, Action? done)
        {
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, toast);
                done?.Invoke();
            });
            return modal;
        }

        #endregion
    }
}
