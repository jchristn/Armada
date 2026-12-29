namespace Armada.Tui.Screens.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Ask.Folders;
    using Armada.Tui.Modals;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;
    using TUIKit.Widgets;

    /// <summary>
    /// The conversation list (the dashboard's <c>AskThreadList</c>): folders as a tree with <c>+</c> and <c>-</c>, their counts
    /// and unread totals, then the conversations outside folders, pinned first; unread badges (99+), a "Working" marker while
    /// tracked work is active, "Replying..." while a turn runs, an Archived tag, relative times and "Load more" per folder. A
    /// search is one flat list with the folder of each result. An Admiral without folders shows the flat list and no folder
    /// keys. Keys: <c>Up</c>/<c>Down</c>/<c>Home</c>/<c>End</c>, <c>Left</c> close or go to the parent, <c>Right</c> open,
    /// <c>Enter</c> open a conversation or toggle a folder, <c>n</c> new (in the folder at the cursor), <c>N</c> new folder,
    /// <c>m</c> move to folder, <c>Alt+Up</c>/<c>Alt+Down</c> move the row, <c>/</c> search, <c>A</c> show archived, <c>p</c>
    /// pin, <c>e</c> rename, <c>s</c> summarize, <c>Del</c> delete, <c>.</c> row menu with all of these, <c>R</c> retry. The
    /// mouse opens rows, opens the row menu (right button, or <c>[.]</c> on the cursor row), and drags a row onto another. The
    /// rows are not a TUIKit <c>Tree</c>: it draws one line of text in one style per node, in a single tree. Not thread-safe.
    /// </summary>
    public class AskThreadListView : ArmadaWidget, IPasteTarget, ITextEntry
    {
        #region Public-Members

        /// <summary>
        /// True while the search field or an inline rename has focus: printable keys type into it (TUIKit's
        /// <see cref="ITextEntry"/>).
        /// </summary>
        public bool AcceptsText
        {
            get { return SearchFocused || RenamingId != null; }
        }

        /// <summary>
        /// Search field.
        /// </summary>
        public TextInput SearchInput { get; } = new TextInput();

        /// <summary>
        /// Inline rename field.
        /// </summary>
        public TextInput RenameInput { get; } = new TextInput();

        /// <summary>
        /// Cursor row: an index into the rows of <see cref="ConversationListStore.Rows"/>.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// The search field has focus.
        /// </summary>
        public bool SearchFocused { get; private set; } = false;

        /// <summary>
        /// Conversation or folder being renamed, or null.
        /// </summary>
        public string? RenamingId { get; private set; } = null;

        /// <summary>
        /// Raised when the list asks to be closed (narrow overlay, after opening a thread).
        /// </summary>
        public event EventHandler? CloseRequested;

        /// <summary>
        /// Raised to start a new conversation, with the folder it goes into, or empty for none.
        /// </summary>
        public event EventHandler<string>? NewRequested;

        /// <summary>
        /// The dialogs of folders.
        /// </summary>
        public AskFolderDialogs Dialogs { get; }

        /// <summary>
        /// Whether <c>Alt+Up</c> and <c>Alt+Down</c> move the row at the cursor: a folder, or a conversation in one.
        /// </summary>
        public bool MovesRow
        {
            get { return MovableItem() != null; }
        }

        #endregion

        #region Private-Members

        private const string _MenuMark = "[.]";
        private readonly TuiContext _Context;
        private readonly AskController _Ask;
        private int _Top = 0;
        private int _RowsVisible = 5;
        private int _Width = 0;
        private string? _CursorKey = null;
        private bool _Placed = false;
        private string? _PressedKey = null;
        private string? _DragKey = null;
        private readonly List<int> _RowAt = new List<int>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="ask">Ask session.</param>
        public AskThreadListView(TuiContext context, AskController ask)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Ask = ask ?? throw new ArgumentNullException(nameof(ask));
            SearchInput.Placeholder = "Search conversations";
            SearchInput.Value = ask.Search;
            SearchInput.ValueChanged += (s, e) => _Ask.SetSearch(e.NewValue ?? "");
            RenameInput.MaxLength = 200;
            _CursorKey = ask.Conversation.ConversationId;
            Dialogs = new AskFolderDialogs(context, ask);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The row under the cursor.
        /// </summary>
        /// <returns>Row, or null for an empty list.</returns>
        public FolderListRow? CurrentRow()
        {
            SyncCursor();
            return RowAtCursor();
        }

        /// <summary>
        /// The conversation under the cursor.
        /// </summary>
        /// <returns>Conversation, or null on any other row.</returns>
        public Conversation? Current()
        {
            return CurrentRow()?.Conversation;
        }

        /// <summary>
        /// The keys of the row at the cursor, for the status bar.
        /// </summary>
        /// <returns>Hints.</returns>
        public HintList RowHints()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Folder != null)
            {
                return HintList.Of("Enter", row.Expanded ? "Close" : "Open|verb").Add("n", "New conversation here").Add(".", "Actions").Add("N", "New folder here")
                    .Add("m", "Move to folder...").Add("Alt+Up/Down", "Move").Add("e", "Rename").Add("Del", "Delete").Add("/", "Search");
            }

            HintList hints = HintList.Of("Enter", "Open|verb").Add("n", row?.FolderId != null ? "New conversation here" : "New").Add("/", "Search").Add(".", "Actions");
            if (HasTree) hints.Add("N", row?.FolderId != null ? "New folder here" : "New folder");
            if (_Ask.Folders.HasFolders && row?.Conversation != null) hints.Add("m", "Move to folder...");
            if (MovesRow) hints.Add("Alt+Up/Down", "Move");
            return hints;
        }

        /// <summary>
        /// Start renaming the conversation or folder under the cursor.
        /// </summary>
        /// <returns>True when renaming.</returns>
        public bool BeginRename()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Conversation == null && row?.Folder == null) return false;
            RenamingId = row.Key;
            RenameInput.MaxLength = row.Folder != null ? ConversationFolder.MaxNameLength : AskCommands.MaxTitleLength;
            RenameInput.Value = row.Folder?.Name ?? row.Conversation?.Title ?? "";
            RenameInput.ApplyTheme(Theme);
            RenameInput.Localizer = Localizer;
            RenameInput.OnFocusChanged(true);
            return true;
        }

        /// <summary>
        /// Open the menu of the row under the cursor: everything the keys do.
        /// </summary>
        /// <returns>True when shown.</returns>
        public bool ShowRowMenu()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Folder != null)
            {
                ActionMenu.Show(_Context.Modals, _Context.Loc.T("Folder actions for {{name}}", LocalizationArgs.Of("name", row.Folder.Name)), FolderActions(row, row.Folder), _Context.Loc, Theme);
                return true;
            }

            Conversation? t = row?.Conversation;
            if (t == null) return false;
            string title = _Context.Loc.T("Actions for {{title}}", LocalizationArgs.Of("title", String.IsNullOrEmpty(t.Title) ? T("New conversation") : t.Title));
            ActionMenu.Show(_Context.Modals, title, ConversationActions(row!, t), _Context.Loc, Theme);
            return true;
        }

        /// <inheritdoc />
        public bool HandlePaste(string text)
        {
            if (RenamingId != null) return RenameInput.HandlePaste(text);
            if (!SearchFocused) FocusSearch();
            return SearchInput.HandlePaste(text);
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (RenamingId != null) return HandleRenameKey(key);
            if (SearchFocused) return HandleSearchKey(key);
            SyncCursor();
            Place(Cursor);
            bool plain = (key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt)) == 0;
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (IsAltOnly(key)) return StepRow(true);
                    if (!plain) return false;
                    if (!MoveTo(Cursor - 1, -1)) FocusSearch();
                    return true;
                case KeyCode.Down:
                    if (IsAltOnly(key)) return StepRow(false);
                    if (!plain) return false;
                    MoveTo(Cursor + 1, 1);
                    return true;
                case KeyCode.Left:
                    return plain && HasTree && CloseOrLeave();
                case KeyCode.Right:
                    return plain && HasTree && OpenOrEnter();
                case KeyCode.PageUp:
                    if (!MoveTo(Math.Max(0, Cursor - _RowsVisible), -1)) MoveTo(0, 1);
                    return true;
                case KeyCode.PageDown:
                    if (!MoveTo(Cursor + _RowsVisible, 1)) MoveTo(Int32.MaxValue, -1);
                    return true;
                case KeyCode.Home:
                    MoveTo(0, 1);
                    return true;
                case KeyCode.End:
                    MoveTo(Int32.MaxValue, -1);
                    return true;
                case KeyCode.Enter:
                    if (!plain) return false;
                    return OpenCurrent();
                case KeyCode.Delete:
                    return DeleteCurrent();
                case KeyCode.Character:
                    if (!plain) return false;
                    return HandleChar((char)key.Rune);
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind == MouseEventKind.Wheel)
            {
                SyncCursor();
                bool up = mouse.Button == MouseButton.WheelUp;
                MoveTo(Cursor + (up ? -1 : 1), up ? -1 : 1);
                return true;
            }

            if (mouse.Kind == MouseEventKind.Move) return Drag(mouse);
            if (mouse.Kind == MouseEventKind.Release) return Release(mouse);
            if (mouse.Kind != MouseEventKind.Press) return false;
            _PressedKey = null;
            _DragKey = null;
            if (RenamingId != null) EndRename(false);
            if (mouse.Y == 1)
            {
                FocusSearch();
                return true;
            }

            if (mouse.Y == 2)
            {
                _Ask.SetIncludeArchived(!_Ask.IncludeArchived);
                return true;
            }

            FolderListRow? row = RowAt(mouse.Y);
            if (row == null || !row.Selectable) return true;
            bool menu = mouse.Button == MouseButton.Right || (row.Key == CurrentRow()?.Key && OnMenuMark(mouse, row));
            Place(IndexOf(row.Key));
            if (menu) ShowRowMenu();
            // The button may come up on another row: what happens is decided then.
            else if (mouse.Button == MouseButton.Left) _PressedKey = row.Key;
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            if (width < 8 || height < 4) return;
            _Width = width;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            SyncCursor();
            string head = T("Conversations").ToUpperInvariant();
            SurfaceText.Draw(surface, 0, 0, head, IsFocused ? Theme.Accent.WithAttribute(CellAttributes.Bold, true) : Theme.Muted, width);
            string newHint = "n " + T("New");
            SurfaceText.Draw(surface, Math.Max(TextCells.Width(head) + 1, width - TextCells.Width(newHint)), 0, newHint, Theme.Muted, width);
            SurfaceText.Draw(surface, 0, 1, "/", Theme.Muted, 1);
            SearchInput.ApplyTheme(Theme);
            SearchInput.Localizer = Localizer;
            SearchInput.Render(new SurfaceView(surface, new Rect(2, 1, width - 2, 1)));
            SurfaceText.Draw(surface, 0, 2, (_Ask.IncludeArchived ? "[x] " : "[ ] ") + T("Show archived") + " (A)", Theme.Muted, width);

            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            _RowAt.Clear();
            int y = 4;
            if (_Ask.ListError != null)
            {
                foreach (string line in TextCells.Wrap("! " + T(_Ask.ListError) + "  (R " + T("Retry") + ")", width))
                {
                    if (y >= height) break;
                    SurfaceText.Draw(surface, 0, y++, line, Theme.Error, width);
                }

                return;
            }

            if (rows.Count == 0 && !_Ask.ListLoading)
            {
                string empty = _Ask.Search.Trim().Length > 0 ? T("No conversations match your search.") : T("No conversations yet. Start one to ask a question or kick off work.");
                foreach (string line in TextCells.Wrap(empty, width))
                {
                    if (y >= height) break;
                    SurfaceText.Draw(surface, 0, y++, line, Theme.Muted, width);
                }

                return;
            }

            int room = Math.Max(1, height - 4 - (_Ask.ListLoading ? 1 : 0));
            Scroll(rows, room);
            _RowsVisible = 0;
            for (int i = _Top; i < rows.Count && y < 4 + room; i++)
            {
                int lines = HeightOf(rows[i]);
                RenderListRow(surface, rows[i], i == Cursor, y, width);
                for (int line = 0; line < lines; line++) _RowAt.Add(i);
                y += lines;
                if (y <= 4 + room) _RowsVisible++;
            }

            _RowsVisible = Math.Max(1, _RowsVisible);
            if (_Ask.ListLoading && height > 0) SurfaceText.Draw(surface, 0, height - 1, T("Loading conversations..."), Theme.Muted, width);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnFocusChangedCore(bool focused)
        {
            if (!focused)
            {
                _PressedKey = null;
                _DragKey = null;
                SearchFocused = false;
                SearchInput.OnFocusChanged(false);
            }
        }

        #endregion

        #region Private-Methods

        // Whether folders are in the list, so that their keys work.
        private bool HasTree
        {
            get { return !_Ask.Folders.Flat; }
        }

        private static bool IsAltOnly(KeyEvent key)
        {
            return (key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt)) == KeyModifiers.Alt;
        }

        private static int HeightOf(FolderListRow row)
        {
            return row.Kind == FolderListRowKindEnum.Conversation ? 2 : 1;
        }

        // The list is narrow: a level takes two cells only where there is room for them.
        private static int Indent(FolderListRow row, int width)
        {
            return (row.Depth - 1) * (width >= 32 ? 2 : 1);
        }

        private void Scroll(IReadOnlyList<FolderListRow> rows, int room)
        {
            _Top = Math.Clamp(_Top, 0, Math.Max(0, rows.Count - 1));
            // The first row brings the headings above it.
            int first = Cursor;
            while (first > 0 && rows[first - 1].Kind == FolderListRowKindEnum.Heading) first--;
            if (first < _Top) _Top = first;
            while (_Top < Cursor && rows.Skip(_Top).Take(Cursor - _Top + 1).Sum(HeightOf) > room) _Top++;
            int below = rows.Skip(_Top).Sum(HeightOf);
            while (_Top > 0 && below + HeightOf(rows[_Top - 1]) <= room) below += HeightOf(rows[--_Top]);
        }

        private void RenderListRow(ISurface surface, FolderListRow row, bool cursor, int y, int width)
        {
            if (row.Conversation != null)
            {
                RenderRow(surface, row, row.Conversation, cursor, y, width);
            }
            else
            {
                CellStyle style = cursor && IsFocused ? Theme.Selection : cursor ? Theme.SelectionInactive : Theme.Text;
                SurfaceText.FillRow(surface, 0, y, width, style);
                int x = Indent(row, width) + (row.Kind == FolderListRowKindEnum.Heading ? 0 : row.Folder != null ? 1 : 3);
                if (row.Folder != null) RenderFolder(surface, row, row.Folder, style, cursor, x, y, width);
                else if (row.Kind == FolderListRowKindEnum.Heading)
                    SurfaceText.Draw(surface, 0, y, row.EmployeeId != null ? _Ask.Executives.Label(row.EmployeeId) : T("No folder"), Theme.Muted.WithAttribute(CellAttributes.Bold, true), width);
                else if (row.Kind == FolderListRowKindEnum.More) SurfaceText.Draw(surface, x - 1, y, "[" + T("Load more") + "]", cursor ? style : Theme.Link, width - x + 1);
                else SurfaceText.Draw(surface, x, y, row.Kind == FolderListRowKindEnum.Empty ? T("This folder is empty.") : T("Loading..."), Theme.Muted, width - x);
            }

            // The arrow says where the dragged row would land, the cross that it cannot.
            if (_DragKey == row.Key && _PressedKey != _DragKey) SurfaceText.Draw(surface, 0, y, DropAllowed(row) ? "->" : "x ", Theme.Warning.WithAttribute(CellAttributes.Bold, true), 2);
        }

        private void RenderFolder(ISurface surface, FolderListRow row, ConversationFolder folder, CellStyle style, bool cursor, int x, int y, int width)
        {
            bool holdsOpen = !row.Expanded && ConversationFolderLogic.VisibleFolderOf(_Ask.Folders.List.Folders, _Ask.Conversation.Thread?.FolderId)?.Id == folder.Id;
            if (holdsOpen) SurfaceText.Draw(surface, 0, y, ">", style.WithForeground(Theme.Accent.Foreground), 1);
            SurfaceText.Draw(surface, x, y, row.Expanded ? "- " : "+ ", style.WithForeground(Theme.Accent.Foreground), 2);
            if (RenamingId == row.Key)
            {
                RenameInput.Render(new SurfaceView(surface, new Rect(x + 2, y, Math.Max(1, width - x - 2), 1)));
                return;
            }

            string unread = folder.TotalUnread > 0 ? " (" + (folder.TotalUnread > 99 ? "99+" : folder.TotalUnread.ToString(CultureInfo.InvariantCulture)) + ")" : "";
            string count = " " + folder.TotalConversations.ToString(CultureInfo.InvariantCulture);
            int right = width - TextCells.Width(count + unread) - (cursor ? _MenuMark.Length + 1 : 0);
            CellStyle name = holdsOpen || unread.Length > 0 ? style.WithAttribute(CellAttributes.Bold, true) : style;
            SurfaceText.Draw(surface, x + 2, y, folder.Name, name, right - x - 2);
            right += SurfaceText.Draw(surface, right, y, count, style.WithForeground(Theme.Muted.Foreground), width - right);
            if (unread.Length > 0) SurfaceText.Draw(surface, right, y, unread, style.WithForeground(Theme.Warning.Foreground).WithAttribute(CellAttributes.Bold, true), width - right);
            if (cursor) SurfaceText.Draw(surface, width - _MenuMark.Length, y, _MenuMark, style, _MenuMark.Length);
        }

        private void RenderRow(ISurface surface, FolderListRow listRow, Conversation thread, bool cursor, int y, int width)
        {
            bool open = thread.Id == _Ask.Conversation.ConversationId;
            int left = Indent(listRow, width) + 3;
            int unread = open ? 0 : thread.UnreadCount;
            CellStyle row = cursor && IsFocused ? Theme.Selection : cursor ? Theme.SelectionInactive : open ? Theme.Text.WithAttribute(CellAttributes.Bold, true) : Theme.Text;
            SurfaceText.FillRow(surface, 0, y, width, row);
            if (y + 1 < surface.Size.Height) SurfaceText.FillRow(surface, 0, y + 1, width, cursor ? row : Theme.Text);
            string marker = (open ? ">" : " ") + new string(' ', left - 3) + (thread.Pinned ? "^ " : "  ");
            if (RenamingId == thread.Id)
            {
                SurfaceText.Draw(surface, 0, y, marker, row, left);
                RenameInput.Render(new SurfaceView(surface, new Rect(left, y, Math.Max(1, width - left), 1)));
            }
            else
            {
                string badge = unread > 0 ? " " + (unread > 99 ? "99+" : unread.ToString(CultureInfo.InvariantCulture)) : "";
                string title = String.IsNullOrEmpty(thread.Title) ? T("New conversation") : thread.Title;
                SurfaceText.Draw(surface, 0, y, marker, row.WithForeground(Theme.Accent.Foreground), left);
                SurfaceText.Draw(surface, left, y, title, unread > 0 ? row.WithAttribute(CellAttributes.Bold, true) : row, width - left - TextCells.Width(badge));
                if (badge.Length > 0) SurfaceText.Draw(surface, width - TextCells.Width(badge), y, badge, row.WithForeground(Theme.Warning.Foreground).WithAttribute(CellAttributes.Bold, true), TextCells.Width(badge));
            }

            if (y + 1 >= surface.Size.Height) return;
            CellStyle sub = (cursor ? row : Theme.Text).WithForeground(Theme.Muted.Foreground);
            int x = left;
            if (cursor)
            {
                width -= _MenuMark.Length + 1;
                SurfaceText.Draw(surface, width + 1, y + 1, _MenuMark, sub, _MenuMark.Length);
            }

            bool working = AskThreadListLogic.IsWorking(thread, _Ask.Activity);
            bool replying = AskThreadListLogic.IsReplying(thread, _Ask.Activity);
            if (working) x += SurfaceText.Draw(surface, x, y + 1, "* " + T("Working") + "  ", sub.WithForeground(Theme.Info.Foreground), width - x);
            else if (replying) x += SurfaceText.Draw(surface, x, y + 1, T("Replying...") + "  ", sub.WithForeground(Theme.Info.Foreground), width - x);
            if (thread.Archived) x += SurfaceText.Draw(surface, x, y + 1, "[" + T("Archived") + "]  ", sub, width - x);
            if (thread.LastMessageUtc != null) x += SurfaceText.Draw(surface, x, y + 1, _Context.Loc.FormatRelative(thread.LastMessageUtc.Value, _Context.Clock.UtcNow) + "  ", sub, width - x);
            // In a search the folder of a result is not to be seen from where it stands.
            string path = HasTree ? "" : ConversationFolderLogic.FolderPath(_Ask.Folders.List.Folders, thread.FolderId);
            if (path.Length > 0 && x < width) SurfaceText.Draw(surface, x, y + 1, path, sub, width - x);
        }

        private List<ActionMenuItem> FolderActions(FolderListRow row, ConversationFolder folder)
        {
            Dictionary<string, object?> name = LocalizationArgs.Of("name", folder.Name);
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem(row.Expanded ? _Context.Loc.T("Collapse {{name}}", name) : _Context.Loc.T("Expand {{name}}", name), () => _Ask.Folders.Expand(folder, !row.Expanded), "Enter"),
                new ActionMenuItem("New conversation here", () => NewRequested?.Invoke(this, folder.Id), "n"),
                new ActionMenuItem("New folder here", () => CreateFolder(folder.Id, folder.EmployeeId), "N"),
                new ActionMenuItem("Rename", () => BeginRename(), "e"),
                new ActionMenuItem("Move to folder...", () => Dialogs.Move(FolderDragItem.OfFolder(folder.Id), folder.EmployeeId), "m")
            };
            AddSteps(items, FolderDragItem.OfFolder(folder.Id));
            items.Add(new ActionMenuItem("Delete", () => Dialogs.Delete(folder), "Del") { Destructive = true });
            return items;
        }

        private List<ActionMenuItem> ConversationActions(FolderListRow row, Conversation t)
        {
            FolderDragItem item = FolderDragItem.OfConversations(t.Id);
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Rename", () => BeginRename(), "e"),
                new ActionMenuItem(t.Pinned ? "Unpin" : "Pin", () => _Ask.TogglePin(t), "p"),
                new ActionMenuItem("Summarize", () => _Ask.Summarize(t), "s"),
                new ActionMenuItem(t.Archived ? "Unarchive" : "Archive", () => _Ask.ToggleArchive(t))
            };
            if (_Ask.Folders.HasFolders)
            {
                items.Add(new ActionMenuItem("Move to folder...", () => Dialogs.Move(item, t.EmployeeId), "m"));
                if (ConversationFolderLogic.FiledIn(_Ask.Folders.List, t) != null)
                {
                    if (HasTree) AddSteps(items, item);
                    items.Add(new ActionMenuItem("Take out of folder", () => Dialogs.Drop(item, new FolderDropTarget(FolderDropTargetKindEnum.Unfiled))));
                }
            }

            if (HasTree)
            {
                if (row.FolderId != null) items.Add(new ActionMenuItem("New conversation here", () => NewRequested?.Invoke(this, row.FolderId), "n"));
                items.Add(new ActionMenuItem(row.FolderId != null ? "New folder here" : "New folder", () => CreateFolder(row.FolderId, t.EmployeeId), "N"));
            }

            items.Add(new ActionMenuItem("Delete", () => _Ask.Delete(t), "Del") { Destructive = true });
            return items;
        }

        private void AddSteps(List<ActionMenuItem> items, FolderDragItem item)
        {
            FolderMove? up = ConversationFolderLogic.PlanStep(_Ask.Folders.List, item, true);
            FolderMove? down = ConversationFolderLogic.PlanStep(_Ask.Folders.List, item, false);
            items.Add(new ActionMenuItem("Move up", () => _Ask.Folders.Move(up!), "Alt+Up") { Enabled = up != null });
            items.Add(new ActionMenuItem("Move down", () => _Ask.Folders.Move(down!), "Alt+Down") { Enabled = down != null });
        }

        private int IndexOf(string? key)
        {
            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Key == key) return i;
            }

            return -1;
        }

        private FolderListRow? RowAtCursor()
        {
            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            return Cursor >= 0 && Cursor < rows.Count ? rows[Cursor] : null;
        }

        private void SyncCursor()
        {
            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            // Until the person moves, the cursor is on the open conversation, or on the closed folder it is in.
            if (!_Placed) _CursorKey = _Ask.Conversation.ConversationId;
            int at = IndexOf(_CursorKey);
            if (at < 0 && !_Placed && HasTree) at = IndexOf(ConversationFolderLogic.VisibleFolderOf(_Ask.Folders.List.Folders, _Ask.Conversation.Thread?.FolderId)?.Id);
            if (at < 0) at = Nearest(rows, Cursor, 1);
            if (at < 0) at = Nearest(rows, Cursor, -1);
            Cursor = Math.Max(0, at);
            if (_Placed) _CursorKey = RowAtCursor()?.Key;
        }

        private static int Nearest(IReadOnlyList<FolderListRow> rows, int from, int direction)
        {
            for (int i = Math.Clamp(from, 0, Math.Max(0, rows.Count - 1)); i >= 0 && i < rows.Count; i += direction)
            {
                if (rows[i].Selectable) return i;
            }

            return -1;
        }

        private void Place(int index)
        {
            Cursor = Math.Max(0, index);
            _CursorKey = RowAtCursor()?.Key;
            _Placed = _CursorKey != null;
        }

        // To the row, or the next one in the direction that the cursor can stand on; false when there is none.
        private bool MoveTo(int index, int direction)
        {
            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            if (index < 0 || (index >= rows.Count && direction > 0)) return false;
            int at = Nearest(rows, index, direction);
            if (at < 0) return false;
            Place(at);
            // At the end of the list the next page comes by itself; in a folder that would keep the cursor from going past it.
            if (rows[at].Kind == FolderListRowKindEnum.More && rows[at].FolderId == null) LoadMore(rows[at]);
            return true;
        }

        private void LoadMore(FolderListRow row)
        {
            // The first new row takes the place of the cursor's.
            _CursorKey = null;
            _Placed = true;
            _Ask.Folders.LoadMore(row.FolderId);
        }

        private bool OpenCurrent()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Kind == FolderListRowKindEnum.More)
            {
                LoadMore(row);
                return true;
            }

            if (row?.Folder != null)
            {
                _Ask.Folders.Expand(row.Folder, !row.Expanded);
                return true;
            }

            if (row?.Conversation == null) return false;
            _Context.Navigate(Routing.TabLinks.Conversation(row.Conversation.Id));
            CloseRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }

        private bool DeleteCurrent()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Folder != null) Dialogs.Delete(row.Folder);
            else if (row?.Conversation != null) _Ask.Delete(row.Conversation);
            else return false;
            return true;
        }

        private bool CloseOrLeave()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Folder != null && row.Expanded) _Ask.Folders.Expand(row.Folder, false);
            else if (row?.FolderId != null) Place(IndexOf(row.FolderId));
            return true;
        }

        private bool OpenOrEnter()
        {
            FolderListRow? row = CurrentRow();
            if (row?.Folder == null) return true;
            if (!row.Expanded) _Ask.Folders.Expand(row.Folder, true);
            else MoveTo(Cursor + 1, 1);
            return true;
        }

        private FolderDragItem? MovableItem()
        {
            FolderListRow? row = CurrentRow();
            return HasTree && (row?.Folder != null || (row?.Conversation != null && row.FolderId != null)) ? FolderDragItem.OfRow(row) : null;
        }

        // At the end of the folder the key does nothing, rather than what it does on the rest of the screen.
        private bool StepRow(bool up)
        {
            FolderDragItem? item = MovableItem();
            if (item == null) return false;
            FolderMove? move = ConversationFolderLogic.PlanStep(_Ask.Folders.List, item, up);
            if (move != null) _Ask.Folders.Move(move);
            return true;
        }

        private void CreateFolder(string? parentId, string? employeeId)
        {
            Dialogs.Create(parentId, employeeId ?? _Ask.Executives.ActiveId, folder => Place(IndexOf(folder.Id)));
        }

        private FolderListRow? RowAt(int y)
        {
            IReadOnlyList<FolderListRow> rows = _Ask.Folders.Rows();
            int index = y >= 4 && y - 4 < _RowAt.Count ? _RowAt[y - 4] : -1;
            return index >= 0 && index < rows.Count ? rows[index] : null;
        }

        private bool OnMenuMark(MouseEvent mouse, FolderListRow row)
        {
            bool last = mouse.Y - 3 >= _RowAt.Count || _RowAt[mouse.Y - 3] != _RowAt[mouse.Y - 4];
            return (row.Folder != null || row.Conversation != null) && last && mouse.X >= _Width - _MenuMark.Length && mouse.X < _Width;
        }

        private bool DropAllowed(FolderListRow? onto)
        {
            FolderDragItem? item = FolderDragItem.OfRow(_Ask.Folders.Rows().FirstOrDefault(r => r.Key == _PressedKey));
            if (item == null || (onto?.Kind == FolderListRowKindEnum.Heading && onto.EmployeeId != null)) return false;
            return ConversationFolderLogic.PlanDrop(_Ask.Folders.List, item, FolderDropTarget.OfRow(onto)).Move != null;
        }

        private bool Drag(MouseEvent mouse)
        {
            if (_PressedKey == null || !HasTree) return false;
            // A move without the button means that its release was somewhere else.
            if (mouse.Button != MouseButton.Left)
            {
                _PressedKey = null;
                _DragKey = null;
                return false;
            }

            _DragKey = RowAt(mouse.Y)?.Key;
            return true;
        }

        private bool Release(MouseEvent mouse)
        {
            string? pressed = _PressedKey;
            _PressedKey = null;
            _DragKey = null;
            if (pressed == null) return false;
            int from = IndexOf(pressed);
            if (from < 0) return true;
            FolderListRow? onto = RowAt(mouse.Y);
            if (onto?.Key == pressed)
            {
                Place(from);
                OpenCurrent();
                return true;
            }

            FolderDragItem? item = FolderDragItem.OfRow(_Ask.Folders.Rows()[from]);
            if (!HasTree || item == null || mouse.Y < 4 || (onto?.Kind == FolderListRowKindEnum.Heading && onto.EmployeeId != null)) return true;
            Dialogs.Drop(item, FolderDropTarget.OfRow(onto));
            return true;
        }

        private bool HandleChar(char c)
        {
            Conversation? t = Current();
            switch (c)
            {
                case 'n':
                    NewRequested?.Invoke(this, CurrentRow()?.Folder?.Id ?? CurrentRow()?.FolderId ?? "");
                    return true;
                case 'N':
                    if (!HasTree) return false;
                    CreateFolder(CurrentRow()?.Folder?.Id ?? CurrentRow()?.FolderId, CurrentRow()?.Folder?.EmployeeId ?? t?.EmployeeId);
                    return true;
                case 'm':
                    if (!_Ask.Folders.HasFolders || FolderDragItem.OfRow(CurrentRow()) is not FolderDragItem item) return false;
                    Dialogs.Move(item, CurrentRow()?.Folder?.EmployeeId ?? t?.EmployeeId);
                    return true;
                case '/':
                    FocusSearch();
                    return true;
                case 'A':
                    _Ask.SetIncludeArchived(!_Ask.IncludeArchived);
                    return true;
                case 'R':
                    _Ask.Folders.Load();
                    return true;
                case 'p':
                    if (t == null) return false;
                    _Ask.TogglePin(t);
                    return true;
                case 'e':
                    return BeginRename();
                case 's':
                    if (t == null) return false;
                    _Ask.Summarize(t);
                    return true;
                case '.':
                    return ShowRowMenu();
                default:
                    return false;
            }
        }

        private void FocusSearch()
        {
            SearchFocused = true;
            SearchInput.OnFocusChanged(true);
        }

        private bool HandleSearchKey(KeyEvent key)
        {
            if (key.Code == KeyCode.Escape || key.Code == KeyCode.Enter || key.Code == KeyCode.Down || key.Code == KeyCode.Tab)
            {
                SearchFocused = false;
                SearchInput.OnFocusChanged(false);
                return key.Code != KeyCode.Tab;
            }

            return SearchInput.HandleKey(key);
        }

        private bool HandleRenameKey(KeyEvent key)
        {
            if (key.Code == KeyCode.Escape || key.Code == KeyCode.Enter)
            {
                EndRename(key.Code == KeyCode.Enter);
                return true;
            }

            RenameInput.HandleKey(key);
            return true;
        }

        private void EndRename(bool save)
        {
            FolderListRow? row = _Ask.Folders.Rows().FirstOrDefault(r => r.Key == RenamingId);
            RenamingId = null;
            RenameInput.OnFocusChanged(false);
            if (!save) return;
            if (row?.Folder != null) _Ask.Folders.Rename(row.Folder, RenameInput.Value);
            else if (row?.Conversation != null) _Ask.Rename(row.Conversation, RenameInput.Value);
        }

        #endregion
    }
}
