namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The answers that go through the inbox: deny a proposal with a reason, approve and allow from now on, restart a failed
    /// mission, and put any item off until tomorrow. Use on the UI loop thread.
    /// </summary>
    public class InboxAnswers
    {
        #region Private-Members

        private readonly TuiContext _Context;
        private readonly HashSet<string> _Busy = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public InboxAnswers(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The id the inbox knows an item by.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static string IdOf(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return !String.IsNullOrEmpty(item.Inbox?.Id) ? item.Inbox.Id : item.EntityId;
        }

        /// <summary>
        /// Read what only the item's own page carries: why it asks, what is missing, who may answer, the arguments.
        /// </summary>
        /// <param name="item">A proposal.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public void Read(ApprovalItem item)
        {
            string id = IdOf(item);
            ScreenOps.Quiet(_Context, () => _Context.Client.Inbox.GetItemAsync(id), detail =>
            {
                Keep(item, detail);
            });
        }

        /// <summary>
        /// Answer an item with one of its options.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="answer">Answer.</param>
        /// <returns>False when an answer for this item is already on its way.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public bool Send(ApprovalItem item, InboxAnswerRequest answer)
        {
            ArgumentNullException.ThrowIfNull(answer);
            // An approval runs only the proposal as this screen read it.
            if (item.Kind == ApprovalKindEnum.Proposal) answer.ArgumentsBasis ??= item.ArgumentsBasis;
            string id = IdOf(item);
            if (!_Busy.Add(id)) return false;
            TuiTelemetry.RecordApproval(item.Kind, answer.Option, item.CreatedUtc, _Context.Clock.UtcNow);
            ScreenOps.Run(_Context, () => _Context.Client.Inbox.AnswerAsync(id, answer), result =>
            {
                _Busy.Remove(id);
                string message = !String.IsNullOrEmpty(result?.Message) ? result.Message : _Context.Loc.T("Your answer was sent.");
                bool failed = result?.Proposal?.Status == ProposalStatusEnum.Failed;
                // Approved, but what it asked for could not be done.
                if (failed) message = item.Title + ": " + (result!.Proposal!.ErrorText ?? _Context.Loc.T("The action failed."));
                _Context.Notifications.Toast(failed ? NotificationSeverityEnum.Error : NotificationSeverityEnum.Success, message);
                Forget(item);
            }, "The answer could not be sent.", ex =>
            {
                _Busy.Remove(id);
                if (ex is ArmadaApiException api) _Context.ShowError("The answer could not be sent.", api);
                if (ex is ArmadaApiException changed && changed.Code == "ProposalChanged") Forget(item);
                _Context.Status.RefreshInbox();
            });
            return true;
        }

        /// <summary>
        /// Deny a proposal, with a reason if the person gives one.
        /// </summary>
        /// <param name="item">A proposal.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public FormModal Deny(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            FormView form = new FormView();
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Deny", form, _Context, "Deny") { SubmitOnEnter = true, Intro = item.Title, Submit = () => null };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) Send(item, new InboxAnswerRequest { Option = "deny", Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim() });
            });
            return modal;
        }

        /// <summary>
        /// Approve a proposal and let its employee do the same without asking from now on, after a confirmation that says what,
        /// where, until when, and how often this was asked before.
        /// </summary>
        /// <param name="item">A proposal.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public void AllowFromNowOn(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.Proposal == null)
            {
                string id = IdOf(item);
                ScreenOps.Run(_Context, () => _Context.Client.Inbox.GetItemAsync(id), detail =>
                {
                    Keep(item, detail);
                    Allow(item);
                }, "The details could not be loaded.");
                return;
            }

            Allow(item);
        }

        /// <summary>
        /// Restart a failed mission.
        /// </summary>
        /// <param name="item">A failed mission.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public ConfirmDialog Restart(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            string message = _Context.Loc.T("Restart mission \"{{title}}\"? This will reset the mission to Pending status.", LocalizationArgs.Of("title", item.EntityName ?? item.Title));
            return _Context.Confirm("Restart Mission", message, () => Send(item, new InboxAnswerRequest { Option = "restart" }), "Restart");
        }

        /// <summary>
        /// Answer with an option that has no flow of its own, after its question.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="words">The option.</param>
        /// <returns>True when it was asked or sent.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public bool Option(ApprovalItem item, InboxAnswerWords words)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(words);
            InboxAnswerRequest request = new InboxAnswerRequest { Option = words.Option };
            if (words.Question == null) return Send(item, request);
            return _Context.Confirm(words.Label, _Context.Loc.T(words.Question, LocalizationArgs.Of("title", item.EntityName ?? item.Title)), () => Send(item, request), words.Label) != null;
        }

        /// <summary>
        /// Hide an item for a day, or until something changes about it.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public void Snooze(ApprovalItem item)
        {
            string id = IdOf(item);
            ScreenOps.Run(_Context, () => _Context.Client.Inbox.SnoozeAsync(id), snooze =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Put off until tomorrow.");
                Forget(item);
            }, "The item could not be put off.");
        }

        /// <summary>
        /// List what the person put aside, and bring back the one they choose.
        /// </summary>
        public void BringBack()
        {
            ScreenOps.Run(_Context, () => _Context.Client.Inbox.GetSnoozedAsync(), found =>
            {
                List<InboxItem> aside = found ?? new List<InboxItem>();
                if (aside.Count == 0)
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Nothing is put aside.");
                    return;
                }

                List<SelectOption<string>> options = aside.Where(i => i.Id != null).Select(i => new SelectOption<string>(i.Id!, i.Title, i.Detail)).ToList();
                PickerModal<string> picker = new PickerModal<string>("Bring back", options, _Context.Loc, _Context.Theme.Current);
                _Context.Modals.Show(picker, result =>
                {
                    if (result is not SelectOption<string> chosen) return;
                    ScreenOps.Run(_Context, () => _Context.Client.Inbox.SnoozeAsync(chosen.Value, 0), _ =>
                    {
                        ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "It waits for you again.");
                        _Context.Status.RefreshInbox();
                    }, "The answer was not saved. Try again.");
                });
            }, "Failed to load");
        }

        /// <summary>
        /// Put several items off, or restart several failed missions, and say which of them refused.
        /// </summary>
        /// <param name="items">Items.</param>
        /// <param name="restart">True to restart them, false to put them off.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="items"/> is null.</exception>
        public void Several(List<ApprovalItem> items, bool restart)
        {
            ArgumentNullException.ThrowIfNull(items);
            List<string> refused = new List<string>();
            List<ApprovalItem> taken = new List<ApprovalItem>();
            ScreenOps.RunVoid(_Context, async () =>
            {
                foreach (ApprovalItem item in items)
                {
                    try
                    {
                        if (restart) await _Context.Client.Inbox.AnswerAsync(IdOf(item), new InboxAnswerRequest { Option = "restart" }).ConfigureAwait(false);
                        else await _Context.Client.Inbox.SnoozeAsync(IdOf(item)).ConfigureAwait(false);
                        taken.Add(item);
                    }
                    catch (ArmadaApiException ex)
                    {
                        refused.Add(item.Title + ": " + ex.Message);
                    }
                }
            }, () =>
            {
                foreach (ApprovalItem item in taken) Forget(item);
                if (taken.Count > 0) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, restart ? "Your answer was sent." : "Put off until tomorrow.");
                if (refused.Count == 0) return;
                string head = _Context.Loc.T("{count, plural, one {# answer had no effect} other {# answers had no effect}}.", LocalizationArgs.Of("count", refused.Count));
                _Context.Notifications.Toast(NotificationSeverityEnum.Error, head + " " + String.Join(" ", refused));
                _Context.Status.RefreshInbox();
            }, "The answer could not be sent.");
        }

        #endregion

        #region Private-Methods

        private void Allow(ApprovalItem item)
        {
            StandingAllowPreview? standing = item.Proposal?.StandingAllow;
            if (standing == null)
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "This cannot be allowed beforehand. Approve it once, or deny it.");
                return;
            }

            FormView form = new FormView();
            UntilField until = form.AddField("Until", new UntilField(_Context));
            form.MarkClean();
            form.Scope.FocusFirst();
            string who = ProposalText.Who(_Context, item.Proposal!);
            FormModal modal = new FormModal("Approve and allow from now on", form, _Context, "Approve and allow")
            {
                Intro = who + ": " + _Context.Loc.T(PermissionText.Name(standing.Kind)) + ". " + PermissionText.Scopes(_Context.Loc, standing.Scopes, ProposalText.PlaceNames(item.Proposal!)) + ".\n"
                    + _Context.Loc.T("It does this without asking you from now on.") + " "
                    + _Context.Loc.T("Approved before: {{approved}}. Denied before: {{denied}}.", LocalizationArgs.Of("approved", standing.ApprovedBefore, "denied", standing.DeniedBefore)) + " "
                    + (String.IsNullOrEmpty(item.WaitingPeerName) ? "" : _Context.Loc.T("What you allow here, {{name}} can have it do from now on too, and nobody is asked.", LocalizationArgs.Of("name", item.WaitingPeerName)) + " ")
                    + _Context.Loc.T("You can take this back at any time on the page of {{name}}, under Permissions.", LocalizationArgs.Of("name", standing.EmployeeName)),
                Submit = () => null
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                InboxAnswerRequest answer = new InboxAnswerRequest { Option = InboxKindCatalog.ApproveAndAllow, Confirm = true, ExpiresUtc = until.ExpiresUtc() };
                Send(item, answer);
            });
        }

        private static void Keep(ApprovalItem item, InboxItemDetail? detail)
        {
            if (detail?.Proposal == null) return;
            item.Proposal = detail.Proposal;
            item.WaitingPeerName = detail.WaitingPeerName;
            item.ToolName = detail.Proposal.ToolName;
            item.Arguments = detail.Proposal.ArgumentsText;
        }

        internal void Forget(ApprovalItem item)
        {
            _Context.Approvals.Remove(item.Kind, item.EntityId);
            if (item.Inbox != null) _Context.Status.Inbox.Remove(item.Inbox);
            _Context.Status.RefreshInbox();
        }

        #endregion
    }
}
