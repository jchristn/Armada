namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Guards;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The Needs You items of the feedback loop: escalations, disputes, work that a guard froze, work that ran for its
    /// longest time, and budgets that are used up. What each is called, where it opens, what its card says, and its keys.
    /// UI-thread only.
    /// </summary>
    public class FeedbackApprovals
    {
        #region Private-Members

        private readonly TuiContext _Context;
        private readonly InboxAnswers _Answers;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="answers">Sends the answers.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FeedbackApprovals(TuiContext context, InboxAnswers answers)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Answers = answers ?? throw new ArgumentNullException(nameof(answers));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// True for an item of the feedback loop.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>True when this class answers for it.</returns>
        public static bool Handles(InboxItem? inbox)
        {
            return Label(inbox) != null;
        }

        /// <summary>
        /// The name of the kind, in English, with the sign of a dispute or an escalation; or null for another kind.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>Text for the catalog or null.</returns>
        public static string? Label(InboxItem? inbox)
        {
            switch (inbox?.Kind)
            {
                case InboxItemKinds.Escalation: return "^ Question";
                case InboxItemKinds.Dispute: return "<> Dispute";
                case InboxItemKinds.GuardFreeze: return "Limit reached";
                case InboxItemKinds.LineageRenewal: return "Long work";
                case InboxItemKinds.BudgetWarning: return "Budget used up";
                case InboxItemKinds.OrgAlert: return "Organization alert";
                default: return null;
            }
        }

        /// <summary>
        /// What Enter does on an item.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>English label.</returns>
        public static string OpenLabel(InboxItem? inbox)
        {
            return inbox?.Kind == InboxItemKinds.Escalation ? "Open the question" : "Open|verb";
        }

        /// <summary>
        /// True when <see cref="Lines"/> says more than the server's sentence, which is then left out so that the keys fit
        /// on the item's line at 80 columns.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>True when it does.</returns>
        public static bool Explains(InboxItem? inbox)
        {
            return inbox != null && (inbox.Escalation != null || inbox.Dispute != null || Trip(inbox) != null);
        }

        /// <summary>
        /// The page of an item: the escalation, the finding in dispute, the frozen work, or the budgets; null for another kind.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>Address or null.</returns>
        public static string? Route(InboxItem? inbox)
        {
            if (inbox == null || String.IsNullOrEmpty(inbox.EntityId)) return null;
            switch (inbox.Kind)
            {
                case InboxItemKinds.Escalation: return FeedbackLinks.Escalation(inbox.EntityId);
                case InboxItemKinds.Dispute: return FeedbackLinks.Finding(inbox.EntityId);
                case InboxItemKinds.GuardFreeze:
                case InboxItemKinds.LineageRenewal: return String.IsNullOrEmpty(inbox.LineageId) ? TabLinks.FreezesPath : "/lineages/" + Uri.EscapeDataString(inbox.LineageId);
                case InboxItemKinds.BudgetWarning: return inbox.Href != null && (inbox.Href.StartsWith("/employees/", StringComparison.Ordinal) || inbox.Href.StartsWith("/lineages/", StringComparison.Ordinal)) ? inbox.Href : FeedbackLinks.BudgetsPath;
                case InboxItemKinds.OrgAlert: return OrgAlertRoute(inbox.Href);
                default: return null;
            }
        }

        /// <summary>
        /// The keys of an item, with their English labels. Empty for another kind and for a notice.
        /// </summary>
        /// <param name="inbox">Inbox item, or null.</param>
        /// <returns>Keys and labels.</returns>
        public static List<KeyValuePair<string, string>> Keys(InboxItem? inbox)
        {
            List<KeyValuePair<string, string>> keys = new List<KeyValuePair<string, string>>();
            switch (inbox?.Kind)
            {
                case InboxItemKinds.Escalation:
                    keys.Add(new KeyValuePair<string, string>("a", "Give Answer"));
                    break;
                case InboxItemKinds.Dispute:
                    keys.Add(new KeyValuePair<string, string>("a", "Decide"));
                    break;
                case InboxItemKinds.GuardFreeze:
                case InboxItemKinds.LineageRenewal:
                    if (inbox.Options.Contains("release")) keys.Add(new KeyValuePair<string, string>("a", "Go On"));
                    if (inbox.Options.Contains("raise_limit")) keys.Add(new KeyValuePair<string, string>("l", "Raise Limit"));
                    if (inbox.Options.Contains("close_lineage")) keys.Add(new KeyValuePair<string, string>("c", "End Work"));
                    break;
                default:
                    break;
            }

            return keys;
        }

        /// <summary>
        /// Act on a key.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="key">Key.</param>
        /// <returns>True when the key does something for this item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public bool Decide(ApprovalItem item, char key)
        {
            ArgumentNullException.ThrowIfNull(item);
            InboxItem? inbox = item.Inbox;
            if (inbox == null || Keys(inbox).All(k => k.Key[0] != key)) return false;
            switch (inbox.Kind)
            {
                case InboxItemKinds.Escalation:
                    Escalation(item, inbox);
                    return true;
                case InboxItemKinds.Dispute:
                    new FindingDialogs(_Context).Decide(inbox.EntityId!, inbox.Dispute?.Subject ?? inbox.EntityName ?? "", () => _Answers.Forget(item));
                    return true;
                default:
                    if (key == 'l') Raise(item);
                    else if (key == 'c') End(item);
                    else Release(item);
                    return true;
            }
        }

        /// <summary>
        /// What the card of an item says under its title, for somebody who never heard of guards or disputes.
        /// </summary>
        /// <param name="inbox">Inbox item.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="inbox"/> is null.</exception>
        public List<string> Lines(InboxItem inbox)
        {
            ArgumentNullException.ThrowIfNull(inbox);
            List<string> lines = new List<string>();
            if (inbox.Escalation != null)
            {
                EscalationDialogs dialogs = new EscalationDialogs(_Context);
                for (int i = 0; i < inbox.Escalation.Options.Count; i++) lines.Add("  " + dialogs.OptionText(inbox.Escalation, i));
                if (!String.IsNullOrWhiteSpace(inbox.Escalation.Context)) lines.Add(LongText.Start(inbox.Escalation.Context, 400));
            }

            if (inbox.Dispute != null)
            {
                if (inbox.Dispute.HolderEmployeeId != null) lines.Add(ServerWords.Detail(_Context.Loc, inbox));
                lines.Add(Says(inbox.Dispute.Author));
                lines.Add(Says(inbox.Dispute.Addressee));
            }

            GuardEvent? trip = Trip(inbox);
            if (trip != null)
            {
                lines.Add(GuardText.Trip(_Context.Loc, trip.Guard, trip.Used, trip.Limit));
                lines.Add(_Context.Loc.T(GuardText.Help(trip.Guard)));
                lines.Add(_Context.Loc.T("Nothing was lost. Let the work go on, or end it."));
            }

            if (trip == null && !String.IsNullOrEmpty(inbox.AskedBy)) lines.Add(_Context.Loc.T("Asked by") + ": " + inbox.AskedBy);
            if (!String.IsNullOrEmpty(inbox.WaitsKey)) lines.Add(_Context.Loc.T("What waits") + ": " + ServerWords.Say(_Context.Loc, inbox.WaitsKey, null, inbox.Waits));
            return lines;
        }

        #endregion

        #region Private-Methods

        private static string? OrgAlertRoute(string? href)
        {
            const string question = "/inbox?item=";
            if (href == null) return null;
            if (href.StartsWith(question, StringComparison.Ordinal)) return FeedbackLinks.Escalation(Uri.UnescapeDataString(href.Substring(question.Length)));
            return href.StartsWith("/employees/", StringComparison.Ordinal) ? href : null;
        }

        private static GuardEvent? Trip(InboxItem inbox)
        {
            Dictionary<string, string>? values = inbox.MessageParams;
            if (inbox.Kind != InboxItemKinds.GuardFreeze && inbox.Kind != InboxItemKinds.LineageRenewal) return null;
            if (values == null || !values.TryGetValue("guard", out string? guard) || !values.TryGetValue("used", out string? used) || !values.TryGetValue("limit", out string? limit)) return null;
            if (!Enum.TryParse(guard, out GuardEnum kind) || !Int64.TryParse(used, NumberStyles.None, CultureInfo.InvariantCulture, out long count) || !Int64.TryParse(limit, NumberStyles.None, CultureInfo.InvariantCulture, out long most)) return null;
            return new GuardEvent { Guard = kind, Used = count, Limit = most };
        }

        private string Says(DisputePosition side)
        {
            return _Context.Loc.T("{{name}} says", LocalizationArgs.Of("name", FeedbackText.Holder(_Context, side.EmployeeId))) + ": " + LongText.Start(side.Text, 240);
        }

        private void Escalation(ApprovalItem item, InboxItem inbox)
        {
            EscalationDialogs dialogs = new EscalationDialogs(_Context);
            if (inbox.Escalation != null)
            {
                dialogs.Answer(inbox.Escalation, () => _Answers.Forget(item));
                return;
            }

            ScreenOps.Run(_Context, () => _Context.Client.Escalations.GetAsync(inbox.EntityId!), detail =>
            {
                if (detail != null) dialogs.Answer(detail.Escalation, () => _Answers.Forget(item));
            }, "The question could not be read.");
        }

        private void Release(ApprovalItem item)
        {
            _Context.Confirm("Let the work go on?", item.Title + "\n" + _Context.Loc.T("It may do as much again before it stops a second time."), () =>
                _Answers.Send(item, new InboxAnswerRequest { Option = "release" }), "Go On");
        }

        private void End(ApprovalItem item)
        {
            _Context.Confirm("End this work?", item.Title + "\n" + _Context.Loc.T("What runs and what waits is cancelled. What was committed stays on its branches."), () =>
                _Answers.Send(item, new InboxAnswerRequest { Option = "close_lineage" }), "End Work");
        }

        private void Raise(ApprovalItem item)
        {
            GuardEvent? trip = Trip(item.Inbox!);
            FormView form = new FormView();
            InputField limit = form.AddField("New limit", new InputField(), "It holds for this work only.");
            form.MarkClean();
            form.Scope.FocusFirst();
            string now = trip == null ? item.Title : GuardText.Trip(_Context.Loc, trip.Guard, trip.Used, trip.Limit);
            FormModal modal = new FormModal("Raise the limit", form, _Context, "Go On") { SubmitOnEnter = true, Intro = now };
            modal.Submit = () =>
            {
                if (!Int64.TryParse(limit.Value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long number) || number < 1) return "Enter a whole number above zero.";
                return trip != null && number <= trip.Used ? _Context.Loc.T("Enter more than {{used}}, which is used already.", LocalizationArgs.Of("used", _Context.Loc.FormatNumber(trip.Used))) : null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) _Answers.Send(item, new InboxAnswerRequest { Option = "raise_limit", Choice = limit.Value!.Trim() });
            });
        }

        #endregion
    }
}
