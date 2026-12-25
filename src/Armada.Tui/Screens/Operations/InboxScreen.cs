namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Approvals;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;
    using TUIKit.Widgets;

    /// <summary>
    /// Needs You (dashboard <c>Inbox.tsx</c>, route <c>/inbox</c>): everything that waits for the person, in three groups:
    /// decisions, problems, and notices. <c>?tier=decision</c> (<c>Ctrl+A</c>, and the old <c>/approvals</c>) lists only the
    /// decisions, and <c>f</c> switches between the two. Every decision has a single key (<see cref="ApprovalKeys"/>) and, where
    /// it fits, a button that a mouse click runs on its own row. <c>Enter</c> opens the item's page, <c>z</c> puts it off for a
    /// day, <c>Z</c> lists what was put off and brings it back, <c>Space</c> selects several for <c>z</c> and <c>t</c>, <c>M</c> marks the recent alerts read and <c>F5</c> reads the list again. Not thread-safe.
    /// </summary>
    public class InboxScreen : OpsScreen
    {
        #region Public-Members

        /// <summary>
        /// The decision calls.
        /// </summary>
        public ApprovalActions Actions { get; }

        /// <summary>
        /// The answers that go through the inbox.
        /// </summary>
        public InboxAnswers Answers { get; }

        /// <summary>
        /// Selected row among the shown items.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// Only the items that need a decision.
        /// </summary>
        public bool DecisionsOnly { get; }

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                List<KeyValuePair<string, string>> hints = new List<KeyValuePair<string, string>>();
                ApprovalItem? item = Current();
                if (item != null)
                {
                    hints.Add(new KeyValuePair<string, string>("Enter", FeedbackApprovals.OpenLabel(item.Inbox)));
                    hints.AddRange(ApprovalKeys.For(item));
                }

                hints.Add(new KeyValuePair<string, string>("f", DecisionsOnly ? "Show everything" : "Decisions only"));
                hints.Add(new KeyValuePair<string, string>("Space", "Select"));
                hints.Add(new KeyValuePair<string, string>("Z", "Bring back"));
                return hints;
            }
        }

        #endregion

        #region Private-Members

        private const int _HeaderRows = 2;
        private readonly ClickRegionMap<ApprovalButton> _Buttons = new ClickRegionMap<ApprovalButton>();
        private const int _MinimumDetail = 16;
        private const int _ReadableDetail = 24;
        private readonly InlineButtonStyle _ButtonStyle = new InlineButtonStyle();
        private readonly HashSet<string> _Read = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _Marked = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<int, int> _RowItems = new Dictionary<int, int>();
        private readonly FeedbackApprovals _Feedback;
        private string? _Wanted = null;
        private string? _CursorKey = null;
        private int _Top = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public InboxScreen(RouteMatch route, TuiContext context)
            : base(route, context, "InboxScreen", "Needs You")
        {
            Actions = new ApprovalActions(context);
            Answers = new InboxAnswers(context);
            _Feedback = new FeedbackApprovals(context, Answers);
            _Wanted = route.Query.TryGetValue("item", out string? wanted) ? wanted : null;
            DecisionsOnly = route.Query.TryGetValue("tier", out string? tier) && String.Equals(tier, "decision", StringComparison.OrdinalIgnoreCase);
            _Buttons.Invoked += OnButton;
            context.Status.RefreshInbox();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The shown items: decisions first, then problems, then notices, the most urgent first in each group.
        /// </summary>
        /// <returns>Items.</returns>
        public List<ApprovalItem> Items()
        {
            IEnumerable<ApprovalItem> others = Context.Status.Inbox.Where(i => ApprovalSources.FromInbox(i, Context.Loc) == null).Select(i => ApprovalSources.FromOther(i, Context.Loc));
            return Context.Approvals.Items.Concat(others)
                .Where(i => !DecisionsOnly || i.Tier == InboxTierEnum.Decision)
                .OrderBy(i => i.Tier)
                .ThenByDescending(i => i.Urgency)
                .ThenBy(i => i.Inbox?.WaitingSinceUtc ?? i.CreatedUtc)
                .ToList();
        }

        /// <summary>
        /// The buttons drawn in the last frame, in this screen's cells.
        /// </summary>
        /// <returns>Regions.</returns>
        public IReadOnlyList<ClickRegion<ApprovalButton>> Buttons()
        {
            return _Buttons.Regions;
        }

        /// <summary>
        /// The selected item.
        /// </summary>
        /// <returns>Item, or null when nothing waits.</returns>
        public ApprovalItem? Current()
        {
            List<ApprovalItem> items = Items();
            SyncCursor(items);
            return Cursor >= 0 && Cursor < items.Count ? items[Cursor] : null;
        }

        /// <summary>
        /// Run the decision of a key on the selected item.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>True when the key means something for the item.</returns>
        public bool Decide(char key)
        {
            ApprovalItem? item = Current();
            if (item == null) return false;
            List<ApprovalItem> marked = Items().Where(i => _Marked.Contains(i.Key)).ToList();
            if (marked.Count > 0) return DecideMarked(marked, key);
            if (key == 'z')
            {
                Answers.Snooze(item);
                return true;
            }

            if (FeedbackApprovals.Handles(item.Inbox)) return _Feedback.Decide(item, key);
            foreach (KeyValuePair<char, InboxAnswerWords> answer in ApprovalKeys.OtherAnswers(item))
            {
                if (answer.Key == key) return Answers.Option(item, answer.Value);
            }

            switch (item.Kind)
            {
                case ApprovalKindEnum.Proposal:
                    return DecideProposal(item, key);
                case ApprovalKindEnum.MissionReview:
                    if (key == 'a') return Actions.ResolveReview(item, ReviewVerdictEnum.Approve) != null;
                    if (key == 'c') return Actions.ResolveReview(item, ReviewVerdictEnum.Conditional) != null;
                    if (key == 'm') return Actions.ResolveReview(item, ReviewVerdictEnum.MoreWork) != null;
                    if (key == 'd') return Actions.ResolveReview(item, ReviewVerdictEnum.Deny) != null;
                    return false;
                case ApprovalKindEnum.DeploymentApproval:
                    if (key == 'a' || key == 'd') return Actions.DecideDeployment(item, key == 'a') != null;
                    return false;
                case ApprovalKindEnum.FailedLanding:
                    return key == 'l' && Actions.RetryLanding(item);
                case ApprovalKindEnum.StalledCaptain:
                    if (key == 's') return Actions.CaptainAction(item, "stop") != null;
                    if (key == 'R') return Actions.CaptainAction(item, "recall") != null;
                    if (key == 't') return Actions.CaptainAction(item, "restart") != null;
                    return false;
                case ApprovalKindEnum.CliPermission:
                    if (key == 'a') return Actions.AllowCliPermissionOnce(item);
                    if (key == 'A') return Actions.RememberCliPermission(item) != null;
                    if (key == 'b') return Actions.AllowCliPermissionForConversation(item, null) != null;
                    if (key == 'd') return Actions.DenyCliPermission(item) != null;
                    return false;
                case ApprovalKindEnum.FailedMission:
                    return key == 't' && Answers.Restart(item) != null;
                case ApprovalKindEnum.ModelAlert:
                    return key == 'a' && ModelAlertActions.Show(Context, item.Inbox?.ModelAlert);
                default:
                    if (PublishingInbox.Decide(Context, item, key)) return true;
                    if (item.Inbox?.Kind != InboxItemKinds.WakeAttention || (key != 'u' && key != 'p')) return false;
                    return Answers.Send(item, new InboxAnswerRequest { Option = key == 'u' ? "resume" : "pause" });
            }
        }

        /// <inheritdoc />
        public override int DefaultRefreshSeconds()
        {
            return 0;
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Context.Status.RefreshInbox;
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            List<ArmadaCommand> list = new List<ArmadaCommand>();
            list.Add(Cmd("inbox.open", "Open the selected item", () => OpenCurrent()));
            list.Add(Cmd("inbox.approve", "Approve the selected item", () => Decide('a')));
            list.Add(Cmd("inbox.deny", "Deny the selected item", () => Decide('d')));
            list.Add(Cmd("inbox.allow", "Approve and allow from now on", () => Decide('A')));
            list.Add(Cmd("inbox.snooze", "Snooze", () => Decide('z')));
            list.Add(Cmd("inbox.aside", "Bring back", () => Answers.BringBack()));
            list.Add(Cmd("inbox.retry-landing", "Retry the selected landing", () => Decide('l')));
            list.Add(Cmd("inbox.filter", DecisionsOnly ? "Show everything" : "Decisions only", ToggleFilter));
            list.Add(Cmd("inbox.mark-all-read", "Mark all read", () => Context.Notifications.MarkAllRead()));
            return list;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            List<ApprovalItem> items = Items();
            SyncCursor(items);
            if ((key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt)) != 0) return false;
            switch (key.Code)
            {
                case KeyCode.Up:
                    Move(items, Cursor - 1);
                    return true;
                case KeyCode.Down:
                    Move(items, Cursor + 1);
                    return true;
                case KeyCode.PageUp:
                    Move(items, Cursor - 5);
                    return true;
                case KeyCode.PageDown:
                    Move(items, Cursor + 5);
                    return true;
                case KeyCode.Home:
                    Move(items, 0);
                    return true;
                case KeyCode.End:
                    Move(items, items.Count - 1);
                    return true;
                case KeyCode.Enter:
                    return OpenCurrent();
                case KeyCode.Character:
                    if (key.Rune == 'f')
                    {
                        ToggleFilter();
                        return true;
                    }

                    if (key.Rune == 'Z')
                    {
                        Answers.BringBack();
                        return true;
                    }

                    if (key.Rune == ' ')
                    {
                        ApprovalItem? item = Current();
                        if (item != null && item.Tier != InboxTierEnum.Notice && !_Marked.Remove(item.Key)) _Marked.Add(item.Key);
                        return true;
                    }

                    if (key.Rune == 'M' && Context.Notifications.UnreadCount > 0)
                    {
                        Context.Notifications.MarkAllRead();
                        return true;
                    }

                    return Decide((char)key.Rune);
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind != MouseEventKind.Press) return false;
            if (_Buttons.HandleMouse(mouse)) return true;
            if (!_RowItems.TryGetValue(mouse.Y, out int index)) return true;
            Move(Items(), index);
            if (mouse.ClickCount >= 2) OpenCurrent();
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            List<ApprovalItem> items = Items();
            SyncCursor(items);
            _Buttons.Clear();
            _RowItems.Clear();
            RenderHeader(surface, items, width);
            if (items.Count == 0)
            {
                if (Context.Status.InboxError != null)
                {
                    List<string> lines = TextCells.Wrap(ReadFailure(), Math.Max(1, width - 4));
                    for (int i = 0; i < lines.Count && _HeaderRows + i < height; i++) SurfaceText.Draw(surface, 2, _HeaderRows + i, lines[i], Theme.Error, width - 4);
                    return;
                }

                bool loading = !Context.Status.InboxChecked;
                SurfaceText.Draw(surface, 2, _HeaderRows, Tr(loading ? "Loading..." : DecisionsOnly ? "Nothing needs your decision right now." : "You are all caught up."), Theme.Success, width - 4);
                SurfaceText.Draw(surface, 2, _HeaderRows + 1, DecisionsOnly ? "f " + Tr("Show everything") : loading ? "" : Tr("Nothing needs your attention right now."), Theme.Muted, width - 4);
                return;
            }

            ApprovalItem current = items[Cursor];
            if (current.Kind == ApprovalKindEnum.Proposal && current.Proposal == null && _Read.Add(current.Key + "|" + current.ArgumentsBasis)) Answers.Read(current);
            int detailRows = height < 12 ? 0 : Math.Clamp(height / 2, 5, 14);
            RenderList(surface, items, height - _HeaderRows - detailRows, width);
            if (detailRows > 0) RenderDetail(surface, current, height - detailRows, detailRows, width);
        }

        #endregion

        #region Private-Methods

        private bool DecideProposal(ApprovalItem item, char key)
        {
            switch (key)
            {
                case 'a':
                    return Actions.DecideProposal(item, true) || Answers.Send(item, new InboxAnswerRequest { Option = "approve" });
                case 'r':
                    return Actions.DecideProposal(item, false) || Answers.Send(item, new InboxAnswerRequest { Option = "deny" });
                case 'd':
                    return Answers.Deny(item) != null;
                case 'A':
                    Answers.AllowFromNowOn(item);
                    return true;
                case 'x':
                    return Actions.ShowArguments(item) != null;
                case 'e':
                    if (!ApprovalKeys.IsHire(item)) return false;
                    new OrgTreeDialogs(Context).EditRequest(item.EntityId, () => Answers.Forget(item));
                    return true;
                default:
                    return false;
            }
        }

        // Several at once: put off, or restart when every one is a failed mission. Anything else is decided one at a time.
        private bool DecideMarked(List<ApprovalItem> marked, char key)
        {
            if (key == 'z')
            {
                _Marked.Clear();
                Answers.Several(marked, false);
                return true;
            }

            if (key != 't' || marked.Any(i => i.Kind != ApprovalKindEnum.FailedMission))
            {
                ScreenOps.Toast(Context, NotificationSeverityEnum.Info, "Requests are approved one at a time, so that each is read.");
                return true;
            }

            Context.Confirm("Restart all", Tr("This answers all {{count}} at once.", LocalizationArgs.Of("count", marked.Count)), () =>
            {
                _Marked.Clear();
                Answers.Several(marked, true);
            }, "Restart all");
            return true;
        }

        private void ToggleFilter()
        {
            Context.Router.Navigate(DecisionsOnly ? "/inbox" : TabLinks.DecisionsPath, true);
        }

        private void OnButton(ClickRegion<ApprovalButton> region)
        {
            // A button acts on its own row: select it, then run the same decision (and confirmation) as the key.
            List<ApprovalItem> items = Items();
            int index = items.FindIndex(i => i.Key == region.Action.ItemKey);
            if (index < 0) return;
            Move(items, index);
            Decide(region.Action.DecisionKey);
        }

        private static ArmadaCommand Cmd(string id, string title, Action handler)
        {
            return new ArmadaCommand(id, title, CommandMenuEnum.Actions, handler) { Group = "Needs You" };
        }

        private void SyncCursor(List<ApprovalItem> items)
        {
            // The address of a notification names one item. It is selected once, as soon as the list holds it.
            ApprovalItem? wanted = _Wanted == null ? null : items.FirstOrDefault(i => i.EntityId == _Wanted || i.Inbox?.EntityId == _Wanted);
            if (wanted != null)
            {
                _CursorKey = wanted.Key;
                _Wanted = null;
            }

            int known = _CursorKey == null ? -1 : items.FindIndex(i => i.Key == _CursorKey);
            Cursor = known >= 0 ? known : Math.Clamp(Cursor, 0, Math.Max(0, items.Count - 1));
            _CursorKey = Cursor < items.Count ? items[Cursor].Key : null;
        }

        private void Move(List<ApprovalItem> items, int index)
        {
            Cursor = Math.Clamp(index, 0, Math.Max(0, items.Count - 1));
            _CursorKey = Cursor < items.Count ? items[Cursor].Key : null;
        }

        private bool OpenCurrent()
        {
            ApprovalItem? item = Current();
            if (item == null) return false;
            if (item.Kind == ApprovalKindEnum.ModelAlert) return Decide('a');
            if (item.Route == null) return false;
            Context.Navigate(item.Route);
            return true;
        }

        private string MarkedText(List<ApprovalItem> items)
        {
            int count = items.Count(i => _Marked.Contains(i.Key));
            return count == 0 ? "" : "  " + Tr("{{count}} selected", LocalizationArgs.Of("count", count));
        }

        private string ReadFailure()
        {
            return "! " + Tr("Failed to load") + ": " + Context.Status.InboxError + "  (F5 " + Tr("Retry") + ")";
        }

        private void RenderHeader(ISurface surface, List<ApprovalItem> items, int width)
        {
            SurfaceText.FillRow(surface, 0, 0, width, Theme.Header);
            string head = Tr("Needs You") + "  (" + Tr("{{count}} waiting", LocalizationArgs.Of("count", items.Count)) + ")" + MarkedText(items) + (DecisionsOnly ? "  " + Tr("Decisions only") : "");
            SurfaceText.Draw(surface, 1, 0, head, Theme.HeaderAccent, width - 2);
            string right = "F5 " + Tr("Refresh") + "  Enter " + Tr("Open|verb");
            int x = Math.Max(TextCells.Width(head) + 3, width - TextCells.Width(right) - 1);
            if (x + TextCells.Width(right) <= width) SurfaceText.Draw(surface, x, 0, right, Theme.Header.WithForeground(Theme.Muted.Foreground), width);
            if (items.Count > 0 && Context.Status.InboxError != null)
            {
                SurfaceText.Draw(surface, 1, 1, Tr("Needs You could not be read. This is the last known list.") + " " + Tr("Press F5 to retry."), Theme.Warning, width - 2);
                return;
            }

            int unread = Context.Notifications.UnreadCount;
            if (unread == 0) return;
            string newest = Context.Notifications.RenderTitle(Context.Notifications.History.First(n => !n.Read));
            SurfaceText.Draw(surface, 1, 1, Tr("Recent alerts") + " (" + unread.ToString(CultureInfo.InvariantCulture) + ", Ctrl+N; M " + Tr("Mark all read") + "): " + newest, Theme.Muted, width - 2);
        }

        private void RenderList(ISurface surface, List<ApprovalItem> items, int rows, int width)
        {
            if (Cursor < _Top) _Top = Cursor;
            while (_Top < Cursor && Rows(items, _Top, Cursor) > rows) _Top++;
            int y = _HeaderRows;
            int bottom = _HeaderRows + rows;
            for (int i = _Top; i < items.Count && y + 1 < bottom; i++)
            {
                if (Heads(items, i, _Top))
                {
                    SurfaceText.Draw(surface, 1, y++, GroupTitle(items, items[i].Tier), Theme.Accent.WithAttribute(CellAttributes.Bold, true), width - 2);
                    if (y + 1 >= bottom) break;
                }

                _RowItems[y] = i;
                _RowItems[y + 1] = i;
                RenderItem(surface, items[i], i == Cursor, y, width);
                y += 2;
            }
        }

        private bool Heads(List<ApprovalItem> items, int index, int top)
        {
            return !DecisionsOnly && (index == top || items[index].Tier != items[index - 1].Tier);
        }

        private int Rows(List<ApprovalItem> items, int from, int to)
        {
            int rows = 0;
            for (int i = from; i <= to; i++) rows += 2 + (Heads(items, i, from) ? 1 : 0);
            return rows;
        }

        private string GroupTitle(List<ApprovalItem> items, InboxTierEnum tier)
        {
            string title = tier == InboxTierEnum.Decision ? "Waiting for your approval" : tier == InboxTierEnum.Problem ? "Needs intervention" : "Good to know";
            return Tr(title) + " (" + items.Count(i => i.Tier == tier).ToString(CultureInfo.InvariantCulture) + ")";
        }

        private void RenderItem(ISurface surface, ApprovalItem item, bool cursor, int y, int width)
        {
            CellStyle row = cursor ? (IsFocused ? Theme.Selection : Theme.SelectionInactive) : Theme.Text;
            SurfaceText.FillRow(surface, 0, y, width, row);
            if (cursor) SurfaceText.FillRow(surface, 0, y + 1, width, row);
            string urgency = item.Urgency >= 3 ? "!!" : item.Urgency >= 2 ? "! " : "  ";
            int x = SurfaceText.Draw(surface, 0, y, (_Marked.Contains(item.Key) ? "*" : cursor ? ">" : " ") + urgency + " ", row.WithForeground(Theme.Warning.Foreground), 4);
            x += SurfaceText.Draw(surface, x, y, TextCells.PadRight(Tr(ApprovalKeys.Label(item)), width < 80 ? 15 : 20) + " ", row.WithForeground(Theme.Accent.Foreground), width - x);
            string age = Age(item);
            int aw = TextCells.Width(age);
            SurfaceText.Draw(surface, x, y, item.Title, row.WithAttribute(CellAttributes.Bold, true), Math.Max(1, width - x - aw - 2));
            SurfaceText.Draw(surface, width - aw - 1, y, age, row.WithForeground(Theme.Muted.Foreground), aw);
            int bx = 4;
            // The detail gives way to the buttons: what can be done about an item matters more than the end of its text.
            int buttons = ApprovalKeys.For(item).Sum(k => InlineButton.Measure(Tr(k.Value), k.Key) + 2);
            // Short of that, the first few words stay readable, and buttons that no longer fit become "+N".
            string rowDetail = RowDetail(item);
            int detail = Math.Max(Math.Min(TextCells.Width(rowDetail), _ReadableDetail), Math.Max(_MinimumDetail, width - 1 - bx - buttons - 2));
            if (!String.IsNullOrEmpty(rowDetail))
            {
                string line = LongText.Start(rowDetail, width);
                SurfaceText.Draw(surface, bx, y + 1, line, row.WithForeground(Theme.Muted.Foreground), Math.Min(detail, width - 1 - bx));
                bx += Math.Min(TextCells.Width(line), detail) + 3;
            }

            _ButtonStyle.Label = row.WithForeground(Theme.Accent.Foreground).WithAttribute(CellAttributes.Bold, true);
            _ButtonStyle.Hover = _ButtonStyle.Label;
            _ButtonStyle.Key = row.WithForeground(Theme.Muted.Foreground);
            int shown = 0;
            int total = ApprovalKeys.For(item).Count();
            foreach (KeyValuePair<string, string> k in ApprovalKeys.For(item))
            {
                // TUIKit's inline button draws "[Label] k" whole (never half a button) and records its click region. A
                // button that is not the last leaves room for the "+N" that would follow it.
                string label = Tr(k.Value);
                int marker = shown + 1 < total ? 2 + ("+" + (total - shown - 1).ToString(CultureInfo.InvariantCulture)).Length : 0;
                if (bx + InlineButton.Measure(label, k.Key) + marker > width - 1)
                {
                    // Enter shows the rest.
                    SurfaceText.Draw(surface, bx, y + 1, "+" + (total - shown).ToString(CultureInfo.InvariantCulture), _ButtonStyle.Key, width - 1 - bx);
                    break;
                }

                shown++;
                bx += InlineButton.Draw(surface, bx, y + 1, label, k.Key, new ApprovalButton { ItemKey = item.Key, DecisionKey = k.Key[0] }, _Buttons, _ButtonStyle);
                bx += SurfaceText.Draw(surface, bx, y + 1, "  ", _ButtonStyle.Key, width - 1 - bx);
            }
        }

        // The row has room for a few words: for a proposal, who asks says more than the general sentence of the server,
        // which the detail below the list still shows.
        private string RowDetail(ApprovalItem item)
        {
            if (item.Kind == ApprovalKindEnum.Proposal && item.Inbox != null)
            {
                string? name = item.Proposal?.StandingAllow?.EmployeeName ?? Context.Names.Employee(item.Inbox.EmployeeId ?? item.Inbox.ExecutiveId);
                if (!String.IsNullOrEmpty(name)) return Tr("Who asks") + ": " + name;
            }

            return item.Detail;
        }

        private string Age(ApprovalItem item)
        {
            if (item.Kind == ApprovalKindEnum.CliPermission && item.ExpiresUtc != null)
                return item.CliPermission?.ParkedUtc != null ? Tr("Waiting") : CliPermissionText.ExpiresIn(Context.Loc, item.ExpiresUtc.Value, Context.Clock.UtcNow);
            // Since when it waits for a person, as the dashboard says it. Without that time, a decision or an item from an event
            // shows how long the TUI has known it.
            if (item.Inbox?.WaitingSinceUtc != null) return Context.Loc.FormatRelative(item.Inbox.WaitingSinceUtc.Value, Context.Clock.UtcNow);
            return item.Tier == InboxTierEnum.Decision || item.Inbox == null ? Context.Loc.FormatRelative(item.CreatedUtc, Context.Clock.UtcNow) : "";
        }

        private void RenderDetail(ISurface surface, ApprovalItem item, int top, int rows, int width)
        {
            SurfaceText.Draw(surface, 0, top, new string('-', width), Theme.Border, width);
            int y = top + 1;
            int bottom = top + rows;
            List<string> lines = DetailLines(item).SelectMany(l => TextCells.Wrap(l, Math.Max(10, width - 2))).ToList();
            foreach (string line in lines)
            {
                if (y == bottom - 1 && lines.Count > rows - 1)
                {
                    // More than fits: say so, with the key that shows the rest.
                    SurfaceText.Draw(surface, 1, y, "... " + (item.Kind == ApprovalKindEnum.Proposal ? "x " + Tr("Details") : "Enter " + Tr("Open|verb")), Theme.Accent, width - 2);
                    return;
                }

                SurfaceText.Draw(surface, 1, y, line, y == top + 1 ? Theme.Accent : Theme.Text, width - 2);
                y++;
            }

            string? code = item.CliPermission != null ? null : item.Arguments;
            if (String.IsNullOrEmpty(code) || y >= bottom) return;
            SurfaceText.Draw(surface, 1, y++, Tr("Exact arguments") + " (x):", Theme.Muted, width - 2);
            foreach (string line in ApprovalActions.Pretty(code).Split('\n'))
            {
                if (y >= bottom) return;
                SurfaceText.Draw(surface, 3, y++, line, Theme.Code, width - 4);
            }
        }

        private List<string> DetailLines(ApprovalItem item)
        {
            List<string> lines = new List<string>();
            lines.Add(Tr(ApprovalKeys.Label(item)) + ": " + (item.EntityName ?? item.Title) + "   (" + item.EntityId + ")");
            // What would run comes first: it is what the person allows, and a small terminal cuts the rest.
            if (!String.IsNullOrEmpty(item.CliPermission?.InputText)) lines.AddRange(ApprovalActions.Pretty(item.CliPermission.InputText).Split('\n'));
            if (item.Proposal != null) lines.AddRange(ProposalText.Lines(Context, item.Proposal, item.WaitingPeerName));
            else if (!String.IsNullOrEmpty(item.Detail) && item.CliPermission == null) lines.Add(item.Detail);
            if (item.Inbox != null && FeedbackApprovals.Handles(item.Inbox)) lines.AddRange(_Feedback.Lines(item.Inbox));
            if (item.CliPermission?.ParkedUtc != null) lines.Add(CliPermissionText.Remaining(Context.Loc, item.CliPermission, Context.Clock.UtcNow));
            else if (item.ExpiresUtc != null) lines.Add(Expiry(item, item.ExpiresUtc.Value));
            if (item.CliPermission != null)
            {
                string where = CliPermissionText.Where(Context.Loc, item.CliPermission);
                if (where.Length > 0) lines.Add(where);
                if (!item.CliPermission.CanDecide) lines.Add(Tr("An admin must decide this request."));
                else if (!String.IsNullOrEmpty(item.CliPermission.SuggestedRule)) lines.Add(Tr("Suggested rule") + ": " + item.CliPermission.SuggestedRule);
            }

            if (!String.IsNullOrEmpty(item.Source)) lines.Add(Tr("Source") + ": " + Tr(item.Source) + (item.Route != null ? "   " + Tr("Opens") + ": " + item.Route : ""));
            return lines;
        }

        private string Expiry(ApprovalItem item, DateTime expires)
        {
            string text = Tr("Expires") + ": " + Context.Loc.FormatDateTime(expires);
            if (item.Kind == ApprovalKindEnum.CliPermission || item.TimeoutDecision.HasValue) text += "  (" + CliPermissionText.ExpiresIn(Context.Loc, expires, Context.Clock.UtcNow) + ")";
            if (item.TimeoutDecision.HasValue) text += "  " + Tr("Default answer on timeout") + ": " + Tr(item.TimeoutDecision.Value.ToString());
            return text;
        }

        #endregion
    }
}
