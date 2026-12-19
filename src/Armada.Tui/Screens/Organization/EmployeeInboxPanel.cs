namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What was sent to an employee: what waits for it, what it was given and what became of it. Not thread-safe; use on the
    /// UI thread.
    /// </summary>
    public class EmployeeInboxPanel
    {
        #region Public-Members

        /// <summary>
        /// Items, newest first.
        /// </summary>
        public ArmadaGrid<EmployeeInboxItem> Grid { get; } = new ArmadaGrid<EmployeeInboxItem>(i => i.Id);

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
        public EmployeeInboxPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "Nothing was sent to it yet.";
            Grid.AddColumn(new GridColumn<EmployeeInboxItem>("when", "When", i => ScreenOps.Relative(_Context, i.CreatedUtc)) { Width = 9, Style = (i, t) => t.Muted });
            Grid.AddColumn(new GridColumn<EmployeeInboxItem>("state", "State", i => T(State(i))) { Width = 12, Style = (i, t) => i.State == InboxItemStateEnum.Done ? t.Muted : t.Text });
            Grid.AddColumn(new GridColumn<EmployeeInboxItem>("kind", "Kind", i => (i.Urgency == InboxUrgencyEnum.Urgent ? "! " : "") + T(Kind(i.Kind))) { Width = 25, Style = (i, t) => i.Urgency == InboxUrgencyEnum.Urgent && i.State != InboxItemStateEnum.Done ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<EmployeeInboxItem>("body", "What it says", i => First(i.Body)) { Weight = 4, MinWidth = 18, Primary = true });
            Grid.AddColumn(new GridColumn<EmployeeInboxItem>("from", "From", From) { Weight = 2, MinWidth = 12 });
            Grid.Activated += (s, i) => Read();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What an item is.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English label.</returns>
        public static string Kind(InboxItemKindEnum kind)
        {
            switch (kind)
            {
                case InboxItemKindEnum.CompletionNotice: return "Finished work";
                case InboxItemKindEnum.Assignment: return "Assignment";
                case InboxItemKindEnum.ConsultTicket: return "Question from a colleague";
                case InboxItemKindEnum.FindingNotice: return "Finding";
                case InboxItemKindEnum.EscalationAnswer: return "Answer from above";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// What became of an item.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>English label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static string State(EmployeeInboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.State == InboxItemStateEnum.Pending) return "Waiting";
            if (item.State == InboxItemStateEnum.Delivered) return "Being read";
            switch (item.Outcome)
            {
                case null: return "Done";
                case InboxItemOutcomeEnum.Acknowledged: return "Noted";
                case InboxItemOutcomeEnum.Forwarded: return "Passed on";
                default: return item.Outcome.Value.ToString();
            }
        }

        /// <summary>
        /// Load the items of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public void Show(string employeeId)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            Grid.Loader = async (query, token) =>
            {
                EmployeeInboxEnumerateRequest request = new EmployeeInboxEnumerateRequest();
                request.CopyPagingFrom(query.Paging);
                EnumerationResult<EmployeeInboxItem>? page = await _Context.Client.EmployeeInbox.EnumerateAsync(employeeId, request, token).ConfigureAwait(false);
                return page == null ? new GridPage<EmployeeInboxItem>() : new GridPage<EmployeeInboxItem>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Show the whole item under the cursor.
        /// </summary>
        public void Read()
        {
            EmployeeInboxItem? item = Grid.Current;
            if (item == null) return;
            StringBuilder text = new StringBuilder();
            Line(text, "Kind", T(Kind(item.Kind)) + (item.Urgency == InboxUrgencyEnum.Urgent ? ", " + T("Urgent") : ""));
            Line(text, "State", T(State(item)));
            Line(text, "From", From(item));
            if (!String.IsNullOrEmpty(item.ForwardedFromEmployeeId)) Line(text, "Passed on by", _Context.Names.Employee(item.ForwardedFromEmployeeId));
            Line(text, "Sent", EntityUi.Date(_Context, item.CreatedUtc));
            if (item.DeliveredUtc.HasValue) Line(text, "Given to it", EntityUi.Date(_Context, item.DeliveredUtc));
            if (item.DoneUtc.HasValue) Line(text, "Done", EntityUi.Date(_Context, item.DoneUtc));
            if (item.State != InboxItemStateEnum.Done && item.ExpiresUtc.HasValue) Line(text, "Ends unanswered", EntityUi.Date(_Context, item.ExpiresUtc));
            if (!String.IsNullOrEmpty(item.SubjectId)) Line(text, "About", item.SubjectId);
            if (!String.IsNullOrEmpty(item.LineageId)) Line(text, "Lineage", item.LineageId);
            text.Append('\n').Append(String.IsNullOrWhiteSpace(item.Body) ? T("It has no text.") : item.Body.Trim());
            ScreenOps.ShowText(_Context, Kind(item.Kind), text.ToString());
        }

        /// <summary>
        /// Address of the conversation or lineage the item under the cursor belongs to, or null.
        /// </summary>
        /// <returns>Address.</returns>
        public string? Address()
        {
            EmployeeInboxItem? item = Grid.Current;
            if (!String.IsNullOrEmpty(item?.ConversationId)) return TabLinks.Conversation(item.ConversationId);
            return String.IsNullOrEmpty(item?.LineageId) ? null : "/lineages/" + Uri.EscapeDataString(item.LineageId);
        }

        #endregion

        #region Private-Methods

        private string From(EmployeeInboxItem item)
        {
            return _Context.Names.Employee(item.SenderEmployeeId) ?? _Context.Names.Person(item.SenderUserId) ?? "Armada";
        }

        private static string First(string? text)
        {
            return (text ?? "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "-";
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            text.Append(T(label)).Append(": ").Append(EntityUi.Dash(value)).Append('\n');
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
