namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The desk of an employee: what it is told at the start of every turn. How things are, its team, its work, what waits,
    /// its last wakes and the reports from below, each with a link to what it is about. Not thread-safe; use on the UI
    /// thread.
    /// </summary>
    public class DeskPanel
    {
        #region Public-Members

        /// <summary>
        /// The desk.
        /// </summary>
        public LinkDetailView View { get; } = new LinkDetailView();

        /// <summary>
        /// The last desk read, or null.
        /// </summary>
        public Desk? Desk { get; private set; } = null;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public DeskPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            View.CopyRequested += (s, v) => _Context.Clipboard.Copy(v, "Value");
            View.Row("", T("Loading..."), t => t.Muted);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the desk of an employee. What went wrong is said in the panel.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public void Show(string employeeId)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            ScreenOps.Quiet<string?>(_Context, async () =>
            {
                try
                {
                    Desk = await _Context.Client.EmployeeInbox.GetDeskAsync(employeeId).ConfigureAwait(false);
                    return null;
                }
                catch (Armada.Client.ArmadaApiException ex)
                {
                    return ex.Message;
                }
            }, Fill);
        }

        #endregion

        #region Private-Methods

        private void Fill(string? error)
        {
            Desk? desk = Desk;
            View.Reset();
            if (error != null || desk == null)
            {
                View.Row("", error ?? T("The details could not be loaded."), t => t.Error);
                return;
            }

            View.Row("How things are", T(ReportText.Health(desk.Health)), t => ReportText.Status(desk.Health).Length == 0 ? t.Text : StatusBadge.Style(ReportText.Status(desk.Health), t));
            foreach (string reason in desk.HealthReasons) View.Row("", ReportText.HealthReason(_Context.Loc, reason));
            if (desk.LastBrief != null) View.Link("Last brief", desk.LastBrief.Text + When(desk.LastBrief), () => _Context.Navigate(TabLinks.Report(desk.LastBrief.Id)));
            if (desk.Team.Count > 0)
            {
                View.Section("Its team");
                foreach (DeskMember member in desk.Team)
                    View.Link(member.Name, member.Duties + (member.Doing.Count == 0 ? "" : ": " + String.Join("; ", member.Doing)) + (member.Incoming == 0 ? "" : " (" + _Context.Loc.T("{{count}} waiting", Armada.Client.Localization.LocalizationArgs.Of("count", member.Incoming)) + ")"), () => _Context.Navigate("/employees/" + Uri.EscapeDataString(member.EmployeeId)));
                More("team");
            }

            List("What waits for it from below", "escalations", desk.Escalations, _ => "/employees/" + Uri.EscapeDataString(desk.EmployeeId) + "?tab=incoming");
            List("What it asked for", "proposals", desk.Proposals, _ => TabLinks.DecisionsPath);
            List("Work under way", "work", desk.Work, e => ScreenOps.EntityRoute(e.Id.StartsWith(Armada.Core.Constants.VoyageIdPrefix, StringComparison.Ordinal) ? "voyage" : "mission", e.Id));
            List("Backlog items it owns", "objectives", desk.Objectives, e => "/backlog/" + Uri.EscapeDataString(e.Id));
            List("Frozen now", "freezes", desk.Freezes, _ => TabLinks.FreezesPath);
            List("Its last wakes", "wakes", desk.Wakes, e => TabLinks.Wake(e.Id));
            List("Reports from below", "reports", desk.Reports, e => TabLinks.Report(e.Id));
            if (desk.Team.Count + desk.Escalations.Count + desk.Proposals.Count + desk.Work.Count + desk.Objectives.Count + desk.Freezes.Count + desk.Wakes.Count + desk.Reports.Count == 0)
                View.Row("", T("Nothing is on its desk."), t => t.Muted);
        }

        private void List(string title, string key, IReadOnlyList<DeskEntry> entries, Func<DeskEntry, string?> address)
        {
            if (entries.Count == 0) return;
            View.Section(title);
            foreach (DeskEntry entry in entries)
            {
                string? to = address(entry);
                View.Link(State(entry.State), EntityUi.Dash(entry.Text) + When(entry), to == null ? null : () => _Context.Navigate(to));
            }

            More(key);
        }

        private void More(string key)
        {
            if (Desk != null && Desk.Truncated.Contains(key)) View.Row("", T("There are more."), t => t.Muted);
        }

        private string State(string? state)
        {
            if (String.IsNullOrEmpty(state)) return "";
            if (Enum.TryParse(state, out WakeOutcomeEnum outcome) && Enum.IsDefined(outcome)) return WakeText.Outcome(outcome);
            if (Enum.TryParse(state, out ReportHealthEnum health) && Enum.IsDefined(health)) return ReportText.Health(health);
            return Armada.Tui.Services.EnumWords.Say(_Context.Loc, state);
        }

        private string When(DeskEntry entry)
        {
            return entry.Utc.HasValue ? " (" + EntityUi.When(_Context, entry.Utc) + ")" : "";
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
