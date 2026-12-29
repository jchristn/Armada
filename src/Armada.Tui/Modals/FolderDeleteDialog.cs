namespace Armada.Tui.Modals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Theming;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// Asks how to delete a folder of conversations: everything in it, or only the folder. Cancel has the focus. Stays open
    /// while the server deletes, with the progress, and when some conversations could not be deleted, to say how many. Keys:
    /// <c>d</c> delete everything, <c>k</c> keep the conversations, <c>Tab</c> and the arrows with <c>Enter</c>, <c>Esc</c>
    /// cancel; the buttons take clicks. Not thread-safe; the delete itself runs off the UI loop.
    /// </summary>
    public sealed class FolderDeleteDialog : ArmadaDialog
    {
        #region Public-Members

        /// <summary>
        /// What the dialog says now, translated.
        /// </summary>
        public string Message { get; private set; }

        /// <summary>
        /// True while the server deletes.
        /// </summary>
        public bool Busy { get; private set; } = false;

        /// <inheritdoc />
        public override bool CanClose
        {
            get { return !Busy; }
        }

        /// <summary>
        /// Labels of the buttons, translated.
        /// </summary>
        public IReadOnlyList<string> Buttons
        {
            get { return _Buttons; }
        }

        #endregion

        #region Private-Members

        private readonly Func<bool, Action<int, int>, Task<ConversationFolderDeleteResult>> _Delete;
        private readonly Action<bool, ConversationFolderDeleteResult?, ArmadaApiException?> _Finished;
        private readonly IUiDispatcher _Dispatcher;
        private readonly bool _Empty;
        private readonly List<Rect> _Places = new List<Rect>();
        private List<string> _Buttons = new List<string>();
        private int _Selected = 0;
        private bool _Warn = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="folder">Folder, with the totals of its branch.</param>
        /// <param name="delete">Deletes: true keeps the conversations, and the action takes the conversations deleted and those
        /// left. Runs off the UI loop.</param>
        /// <param name="finished">Runs on the UI loop with the choice and the result, or the error.</param>
        /// <param name="dispatcher">UI loop.</param>
        /// <param name="localizer">Localizer.</param>
        /// <param name="theme">Theme.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than the localizer and the theme is null.</exception>
        public FolderDeleteDialog(ConversationFolder folder, Func<bool, Action<int, int>, Task<ConversationFolderDeleteResult>> delete, Action<bool, ConversationFolderDeleteResult?, ArmadaApiException?> finished, IUiDispatcher dispatcher, ITextLocalizer? localizer = null, ArmadaTheme? theme = null)
            : base("Delete folder", localizer, theme)
        {
            ArgumentNullException.ThrowIfNull(folder);
            _Delete = delete ?? throw new ArgumentNullException(nameof(delete));
            _Finished = finished ?? throw new ArgumentNullException(nameof(finished));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            int conversations = folder.TotalConversations + folder.TotalArchived;
            _Empty = conversations + folder.TotalFolders == 0;
            List<string> sentences = new List<string> { Localizer.T("Delete the folder \"{{name}}\"?", LocalizationArgs.Of("name", folder.Name)) };
            if (!_Empty)
            {
                sentences.Add(Localizer.T("This deletes {{conversations}} conversations and {{folders}} subfolders in it.", LocalizationArgs.Of("conversations", conversations, "folders", folder.TotalFolders)));
                if (folder.TotalArchived > 0) sentences.Add(Localizer.T("{{count}} of the conversations are archived.", LocalizationArgs.Of("count", folder.TotalArchived)));
                if (folder.TotalPinned > 0) sentences.Add(Localizer.T("{{count}} of the conversations are pinned.", LocalizationArgs.Of("count", folder.TotalPinned)));
                sentences.Add(T("There is no undo."));
                sentences.Add(T("Keep the conversations to move everything in the folder up one level instead."));
            }

            Message = String.Join(" ", sentences);
            _Buttons = _Empty ? new List<string> { T("Delete"), T("Cancel") } : new List<string> { T("Delete everything"), T("Keep the conversations"), T("Cancel") };
            _Selected = _Buttons.Count - 1;
            FooterHint = " d " + _Buttons[0] + (_Empty ? "" : "  k " + _Buttons[1]) + "  Esc " + T("Cancel") + " ";
            MinContentWidth = 36;
            MaxContentWidth = 76;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Delete the folder.
        /// </summary>
        /// <param name="keep">True to keep the conversations and subfolders, one level up.</param>
        public void Run(bool keep)
        {
            if (Busy || _Warn) return;
            Busy = true;
            Message = T("Loading...");
            _Buttons = new List<string>();
            FooterHint = "";
            _ = Task.Run(async () =>
            {
                ConversationFolderDeleteResult? result = null;
                ArmadaApiException? error = null;
                try
                {
                    result = await _Delete(keep, (deleted, remaining) => _Dispatcher.Post(() => Message = Progress(deleted, remaining))).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    error = ex;
                }
                catch (Exception ex)
                {
                    error = new ArmadaApiException(ex.Message, 0, null, null, null, "DELETE", "/api/v1/conversation-folders", null, null, ex);
                }

                _Dispatcher.Post(() =>
                {
                    Busy = false;
                    if (result != null && !result.Complete)
                    {
                        _Warn = true;
                        Message = Localizer.T("Not everything went: {{count}} conversations could not be deleted, so the folder is still there.", LocalizationArgs.Of("count", result.RemainingConversations));
                        _Buttons = new List<string> { T("Close") };
                        _Selected = 0;
                        FooterHint = " Esc " + T("Close") + " ";
                    }
                    else
                    {
                        Close(null);
                    }

                    _Finished(keep, result, error);
                });
            });
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (Busy) return true;
            if (HandleDismiss(key, null)) return true;
            if (key.Code == KeyCode.Tab || key.Code == KeyCode.Right || key.Code == KeyCode.Down)
            {
                _Selected = (_Selected + 1) % _Buttons.Count;
                return true;
            }

            if (key.Code == KeyCode.Left || key.Code == KeyCode.Up)
            {
                _Selected = (_Selected + _Buttons.Count - 1) % _Buttons.Count;
                return true;
            }

            if (key.Code == KeyCode.Enter) Press(_Selected);
            else if (key.Code == KeyCode.Character && key.Modifiers == KeyModifiers.None && !_Warn)
            {
                if (key.Rune == 'd') Press(0);
                else if (key.Rune == 'k' && !_Empty) Press(1);
            }

            return true;
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (Busy || mouse == null || mouse.Kind != MouseEventKind.Press || mouse.Button != MouseButton.Left) return true;
            int hit = _Places.FindIndex(r => r.Contains(new Point(mouse.X - ContentBounds.X, mouse.Y - ContentBounds.Y)));
            if (hit >= 0 && hit < _Buttons.Count) Press(hit);
            return true;
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override int MeasureContentWidth(int availableWidth)
        {
            int buttons = _Buttons.Sum(b => TextCells.Width(b) + 6);
            return Math.Min(availableWidth, Math.Max(36, Math.Max(buttons, Math.Min(70, TextCells.Width(Message) + 2))));
        }

        /// <inheritdoc />
        protected override int MeasureContentHeight(int contentWidth)
        {
            Lay(contentWidth);
            int text = TextCells.Wrap(Message, Math.Max(1, contentWidth)).Count;
            return _Places.Count == 0 ? text : text + 2 + _Places.Max(p => p.Y);
        }

        /// <inheritdoc />
        protected override void RenderContent(ISurface content)
        {
            int width = content.Size.Width;
            Lay(width);
            int rows = _Places.Count == 0 ? 0 : 1 + _Places.Max(p => p.Y);
            int y = 0;
            foreach (string line in TextCells.Wrap(Message, Math.Max(1, width)).Take(Math.Max(1, content.Size.Height - rows)))
                SurfaceText.Draw(content, 0, y++, line, _Warn ? On(Theme.Warning) : Body(), width);
            int top = Math.Max(0, content.Size.Height - rows);
            for (int i = 0; i < _Places.Count; i++)
            {
                Rect place = new Rect(_Places[i].X, _Places[i].Y + top, _Places[i].Width, 1);
                _Places[i] = place;
                CellStyle style = i == _Selected ? Theme.ButtonFocused : i == 0 && !_Warn ? On(Theme.Error) : Body();
                SurfaceText.Draw(content, place.X, place.Y, "[ " + _Buttons[i] + " ]", style, width - place.X);
            }
        }

        #endregion

        #region Private-Methods

        private string Progress(int deleted, int remaining)
        {
            return Localizer.T("Deleted {{deleted}} conversations, {{remaining}} left.", LocalizationArgs.Of("deleted", deleted, "remaining", remaining));
        }

        // The buttons side by side, and below each other where they do not fit.
        private void Lay(int width)
        {
            _Places.Clear();
            int x = 0;
            int y = 0;
            foreach (string button in _Buttons)
            {
                int cells = TextCells.Width(button) + 4;
                if (x > 0 && x + cells > width)
                {
                    x = 0;
                    y++;
                }

                _Places.Add(new Rect(x, y, cells, 1));
                x += cells + 2;
            }
        }

        private void Press(int button)
        {
            if (_Warn || button == _Buttons.Count - 1) RequestClose(null);
            else Run(button == 1);
        }

        #endregion
    }
}
