namespace Armada.Tui.Ask.Folders
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The conversation list of <see cref="AskController"/>: reads the folders, then the conversations outside folders, then
    /// each open folder, each with its own next page. A search, and an Admiral without folders (its folder list is 404), give
    /// one flat list instead. Moves show at once and are put back when the server refuses. Use on the UI loop; requests run
    /// on the thread pool and post back through the dispatcher.
    /// </summary>
    public sealed class ConversationListStore
    {
        #region Public-Members

        /// <summary>
        /// What is read. In a flat list everything is in <see cref="FolderList.Unfiled"/>.
        /// </summary>
        public FolderList List { get; private set; } = new FolderList();

        /// <summary>
        /// True when the list has no folders in it: a search, an older Admiral, or nothing read yet.
        /// </summary>
        public bool Flat { get; private set; } = true;

        /// <summary>
        /// Whether the Admiral has folders. False until it has answered.
        /// </summary>
        public bool HasFolders { get; private set; } = false;

        /// <summary>
        /// True while the list is read because the person asked for it.
        /// </summary>
        public bool Loading { get; private set; } = false;

        /// <summary>
        /// Why the list could not be read, or null.
        /// </summary>
        public string? Error { get; private set; } = null;

        /// <summary>
        /// Wait before the folders are read again after a change, in milliseconds, so that a burst of events reads once. 0 to
        /// 5000, default 300.
        /// </summary>
        public int ReloadDelayMs
        {
            get { return _ReloadDelayMs; }
            set { _ReloadDelayMs = Math.Clamp(value, 0, 5000); }
        }

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly AskController _Ask;
        private readonly HashSet<string> _Reading = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> _Toggled = new Dictionary<string, bool>(StringComparer.Ordinal);
        private int _ReloadDelayMs = 300;
        private int _Stamp = 0;
        private int _Changes = 0;
        private bool _Scheduled = false;
        private bool _ScheduledAll = false;
        private List<FolderListRow> _Rows = new List<FolderListRow>();
        private FolderList? _RowsOf = null;
        private bool _RowsFlat = true;
        private List<Employee>? _RowsExecutives = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="ask">The session whose search, archived filter and executive apply.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationListStore(TuiContext context, AskController ask)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Ask = ask ?? throw new ArgumentNullException(nameof(ask));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The rows of the list, top to bottom.
        /// </summary>
        /// <returns>Rows.</returns>
        public IReadOnlyList<FolderListRow> Rows()
        {
            List<Employee>? executives = _Ask.Executives.ActiveId == null && _Ask.Executives.All.Count > 1 ? _Ask.Executives.All : null;
            if (ReferenceEquals(_RowsOf, List) && _RowsFlat == Flat && ReferenceEquals(_RowsExecutives, executives)) return _Rows;
            FolderList shown = Flat ? new FolderList().WithPart(null, List.Unfiled) : List;
            _Rows = ConversationFolderLogic.BuildRows(shown, null, executives?.Select(e => e.Id).ToList());
            _RowsOf = List;
            _RowsFlat = Flat;
            _RowsExecutives = executives;
            return _Rows;
        }

        /// <summary>
        /// Read the list from its start.
        /// </summary>
        public void Load()
        {
            Loading = true;
            Error = null;
            Read(false);
        }

        /// <summary>
        /// Read the next page of a folder, or of the conversations outside folders.
        /// </summary>
        /// <param name="folderId">Folder, or null.</param>
        public void LoadMore(string? folderId)
        {
            ConversationPart? part = List.Part(folderId);
            if (part == null || !part.More || Loading || !_Reading.Add(folderId ?? "")) return;
            int stamp = _Stamp;
            bool outside = folderId == null && !Flat;
            ConversationEnumerateQuery query = Query(AskController.ThreadPageSize);
            query.Skip = part.Items.Count;
            query.FolderId = folderId;
            query.Unfiled = outside;
            if (folderId == null) Loading = true;
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    EnumerationResult<Conversation>? page = await client.Conversations.EnumerateAsync(query).ConfigureAwait(false);
                    _Context.Dispatcher.Post(() =>
                    {
                        _Reading.Remove(folderId ?? "");
                        if (stamp != _Stamp) return;
                        if (folderId == null) Loading = false;
                        ConversationPart now = List.Part(folderId) ?? new ConversationPart();
                        List<Conversation> incoming = Incoming(page);
                        IEnumerable<Conversation> all = now.Items.Where(c => !incoming.Any(i => i.Id == c.Id)).Concat(incoming);
                        List = List.WithPart(folderId, new ConversationPart(folderId == null ? AskThreadListLogic.Sort(all) : all.ToList(), HasMore(page)));
                    });
                }
                catch (ArmadaApiException ex)
                {
                    _Context.Dispatcher.Post(() =>
                    {
                        _Reading.Remove(folderId ?? "");
                        if (stamp != _Stamp) return;
                        if (folderId == null) Failed(ex);
                        else ToastFailure();
                    });
                }
            });
        }

        /// <summary>
        /// Fold a changed or new conversation into the list.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="openId">The open conversation, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conversation"/> is null.</exception>
        public void Apply(Conversation conversation, string? openId)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            if (Flat)
            {
                string? executive = _Ask.Executives.ActiveId;
                bool listed = executive == null || conversation.EmployeeId == executive || List.Unfiled.Items.Any(t => t.Id == conversation.Id);
                if (listed) List = List.WithPart(null, new ConversationPart(AskThreadListLogic.ApplyUpdate(List.Unfiled.Items, conversation, _Ask.Query, _Ask.IncludeArchived, openId), List.Unfiled.More));
                return;
            }

            bool filed = !String.IsNullOrEmpty(ConversationFolderLogic.FindConversation(List, conversation.Id)?.FolderId) || !String.IsNullOrEmpty(conversation.FolderId);
            List = ConversationFolderLogic.ApplyConversation(List, conversation, _Ask.IncludeArchived, openId, _Ask.Executives.ActiveId);
            if (filed) ScheduleReload(false);
        }

        /// <summary>
        /// Take a deleted conversation out of the list.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        public void Remove(string id)
        {
            bool filed = !String.IsNullOrEmpty(ConversationFolderLogic.FindConversation(List, id)?.FolderId);
            List = ConversationFolderLogic.RemoveConversations(List, new[] { id });
            if (filed) ScheduleReload(false);
        }

        /// <summary>
        /// A conversation was read: its unread count is zero at once.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <returns>True when a folder around it counts unread messages, so that the folders are to be read again once the
        /// server knows.</returns>
        public bool MarkedRead(string id)
        {
            Conversation? conversation = ConversationFolderLogic.FindConversation(List, id);
            if (conversation == null) return false;
            conversation.UnreadCount = 0;
            return ConversationFolderLogic.FolderChain(List.Folders, conversation.FolderId).Any(f => f.TotalUnread > 0);
        }

        /// <summary>
        /// The folders changed on the server (<c>conversation.folders.changed</c>).
        /// </summary>
        /// <param name="employeeId">Executive, or null when it is not known.</param>
        public void FoldersChanged(string? employeeId)
        {
            string? shown = _Ask.Executives.ActiveId;
            if (shown == null || String.IsNullOrEmpty(employeeId) || employeeId == shown) ScheduleReload(true);
        }

        /// <summary>
        /// Read again after a short wait; calls before that are one.
        /// </summary>
        /// <param name="conversations">True for the conversations too, false for the folders and their counts only.</param>
        public void ScheduleReload(bool conversations)
        {
            _ScheduledAll |= conversations;
            if (_Scheduled) return;
            _Scheduled = true;
            _ = Task.Delay(_ReloadDelayMs).ContinueWith(_ => _Context.Dispatcher.Post(() =>
            {
                _Scheduled = false;
                // A change that is on its way reads again when it is answered.
                if (_Changes > 0 || !_Context.Session.IsSignedIn) return;
                bool all = _ScheduledAll;
                _ScheduledAll = false;
                if (all) Read(true);
                else ReadFolders();
            }), TaskScheduler.Default);
        }

        /// <summary>
        /// Open or close a folder, here and in every other client.
        /// </summary>
        /// <param name="folder">Folder.</param>
        /// <param name="expanded">True to open it.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folder"/> is null.</exception>
        public void Expand(ConversationFolder folder, bool expanded)
        {
            ArgumentNullException.ThrowIfNull(folder);
            if (folder.Collapsed != expanded) return;
            string id = folder.Id;
            _Toggled[id] = !expanded;
            List = List.WithFolders(WithToggles(List.Folders));
            ReadOpenFolders(false, false);
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    await client.ConversationFolders.UpdateAsync(id, new ConversationFolderUpdateRequest { Collapsed = !expanded }).ConfigureAwait(false);
                    _Context.Dispatcher.Post(() => { if (_Toggled.TryGetValue(id, out bool sent) && sent == !expanded) _Toggled.Remove(id); });
                }
                catch (ArmadaApiException ex)
                {
                    _Context.Dispatcher.Post(() =>
                    {
                        _Toggled[id] = expanded;
                        List = List.WithFolders(WithToggles(List.Folders));
                        _Toggled.Remove(id);
                        _Context.ShowError("The folder could not be saved.", ex);
                    });
                }
            });
        }

        /// <summary>
        /// Give a folder another name.
        /// </summary>
        /// <param name="folder">Folder.</param>
        /// <param name="name">Name; an empty one changes nothing.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folder"/> is null.</exception>
        public void Rename(ConversationFolder folder, string name)
        {
            ArgumentNullException.ThrowIfNull(folder);
            string next = (name ?? "").Trim();
            if (next.Length == 0 || next == folder.Name) return;
            string id = folder.Id;
            FolderList after = List.WithFolders(List.Folders.Select(f =>
            {
                if (f.Id != id) return f;
                ConversationFolder copy = ConversationFolderLogic.Copy(f);
                copy.Name = next;
                return copy;
            }));
            Change(after, client => client.ConversationFolders.UpdateAsync(id, new ConversationFolderUpdateRequest { Name = next }), "The folder could not be saved.", null);
        }

        /// <summary>
        /// Move conversations or a folder: shown at once, and put back with the error when the server refuses.
        /// </summary>
        /// <param name="move">Move.</param>
        /// <param name="done">Runs after the server has moved it, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="move"/> is null.</exception>
        public void Move(FolderMove move, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(move);
            if (move.Conversations == null)
            {
                Change(ConversationFolderLogic.ApplyMove(List, move), client => client.ConversationFolders.UpdateAsync(move.FolderId!, move.Folder!), "The folder could not be saved.", done);
                return;
            }

            ConversationMoveRequest request = move.Conversations;
            Change(Flat ? Refiled(request) : ConversationFolderLogic.ApplyMove(List, move),
                client => client.Conversations.MoveAsync(request.ConversationIds, request.FolderId, request.BeforeConversationId), "The conversations could not be moved.", done);
        }

        /// <summary>
        /// Show a folder that was just made, at the top of its parent, which opens.
        /// </summary>
        /// <param name="folder">Folder.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folder"/> is null.</exception>
        public void Added(ConversationFolder folder)
        {
            ArgumentNullException.ThrowIfNull(folder);
            if (List.Folders.Any(f => f.Id == folder.Id)) return;
            _Stamp++;
            folder.Position = ConversationFolderLogic.ChildFolders(List.Folders, folder.ParentFolderId).Select(f => f.Position).DefaultIfEmpty(1).Min() - 1;
            List = List.WithFolders(ConversationFolderLogic.TreeOrder(List.Folders.Append(folder).ToList())).WithPart(folder.Id, new ConversationPart());
            foreach (ConversationFolder around in ConversationFolderLogic.FolderChain(List.Folders, folder.ParentFolderId)) Expand(around, true);
            ScheduleReload(true);
        }

        /// <summary>
        /// Read everything again now, keeping what is on screen until the answer is there.
        /// </summary>
        public void Reload()
        {
            Read(true);
        }

        /// <summary>
        /// Forget everything (sign-out).
        /// </summary>
        public void Clear()
        {
            _Stamp++;
            List = new FolderList();
            Flat = true;
            HasFolders = false;
            Loading = false;
            Error = null;
            _Reading.Clear();
            _Toggled.Clear();
        }

        #endregion

        #region Private-Methods

        // Keeping reads as many conversations of each part as are there now, so that nothing the person opened goes away.
        private void Read(bool keep)
        {
            int stamp = ++_Stamp;
            _Reading.Clear();
            bool search = _Ask.Query.Length > 0;
            ConversationEnumerateQuery query = Query(keep ? SizeOf(List.Unfiled) : AskController.ThreadPageSize);
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    List<ConversationFolder>? folders = await FoldersAsync(client, query.EmployeeId).ConfigureAwait(false);
                    _Context.Dispatcher.Post(() => { if (stamp == _Stamp) SetFolders(folders); });
                    query.Unfiled = folders != null && !search;
                    EnumerationResult<Conversation>? page = await client.Conversations.EnumerateAsync(query).ConfigureAwait(false);
                    _Context.Dispatcher.Post(() =>
                    {
                        if (stamp != _Stamp) return;
                        Loading = false;
                        Error = null;
                        Flat = search || folders == null;
                        List = List.WithPart(null, new ConversationPart(Incoming(page), HasMore(page)));
                        ReadOpenFolders(true, keep);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    // Without a person waiting for it, the list that is there stays.
                    _Context.Dispatcher.Post(() => { if (stamp == _Stamp && Loading) Failed(ex); });
                }
            });
        }

        private void ReadFolders()
        {
            int stamp = _Stamp;
            string? employeeId = _Ask.Executives.ActiveId;
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    List<ConversationFolder>? folders = await FoldersAsync(client, employeeId).ConfigureAwait(false);
                    _Context.Dispatcher.Post(() =>
                    {
                        if (stamp != _Stamp || folders == null) return;
                        SetFolders(folders);
                        ReadOpenFolders(false, true);
                    });
                }
                catch (ArmadaApiException)
                {
                    // Only the counts are older; the next change reads them again.
                }
            });
        }

        // Null when the Admiral has no folders.
        private static async Task<List<ConversationFolder>?> FoldersAsync(ArmadaClient client, string? employeeId)
        {
            try
            {
                return await ArmadaPaging.ReadAllAsync(new ConversationFolderEnumerateRequest { EmployeeId = employeeId }, client.ConversationFolders.EnumerateAsync).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex) when (ConversationFolderLogic.IsWithoutFolders(ex))
            {
                return null;
            }
        }

        private void SetFolders(List<ConversationFolder>? folders)
        {
            HasFolders = folders != null;
            List = List.WithFolders(WithToggles(ConversationFolderLogic.TreeOrder(folders ?? new List<ConversationFolder>())));
        }

        // One after the other: a person with many open folders does not send as many requests at once.
        private void ReadOpenFolders(bool again, bool keep)
        {
            if (Flat) return;
            List<string> open = Rows().Where(r => r.Kind == FolderListRowKindEnum.Folder && r.Expanded).Select(r => r.Key).ToList();
            if (again)
            {
                // What is in a closed folder is read when it opens.
                foreach (string closed in List.Parts.Keys.Where(k => k.Length > 0 && !open.Contains(k)).ToList()) List = List.WithPart(closed, null);
            }

            List<string> wanted = open.Where(id => (again || List.Part(id) == null) && _Reading.Add(id)).ToList();
            if (wanted.Count == 0) return;
            int stamp = _Stamp;
            List<ConversationEnumerateQuery> queries = wanted.Select(id =>
            {
                ConversationEnumerateQuery query = Query(keep ? SizeOf(List.Part(id)) : AskController.ThreadPageSize);
                query.FolderId = id;
                return query;
            }).ToList();
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                foreach (ConversationEnumerateQuery query in queries)
                {
                    if (stamp != Volatile.Read(ref _Stamp)) return;
                    string id = query.FolderId!;
                    ConversationPart? part = null;
                    bool gone = false;
                    try
                    {
                        EnumerationResult<Conversation>? page = await client.Conversations.EnumerateAsync(query).ConfigureAwait(false);
                        part = new ConversationPart(page?.Objects, HasMore(page));
                    }
                    catch (ArmadaApiException ex)
                    {
                        gone = ex.StatusCode == 404;
                    }

                    _Context.Dispatcher.Post(() =>
                    {
                        if (stamp != _Stamp) return;
                        _Reading.Remove(id);
                        if (part != null) ClearOpenUnread(part.Items);
                        else if (!gone) ToastFailure();
                        // A folder that could not be read offers Load more, which tries again.
                        List = List.WithPart(id, part ?? List.Part(id) ?? new ConversationPart(null, true));
                    });
                }
            });
        }

        private void Change(FolderList after, Func<ArmadaClient, Task> call, string errorTitle, Action? done)
        {
            FolderList before = List;
            _Stamp++;
            _Reading.Clear();
            _Changes++;
            List = after;
            ReadOpenFolders(false, false);
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                ArmadaApiException? error = null;
                try
                {
                    await call(client).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    error = ex;
                }

                _Context.Dispatcher.Post(() =>
                {
                    _Changes--;
                    if (error != null)
                    {
                        // With another change on its way, only reading again can tell what is right.
                        if (_Changes == 0)
                        {
                            _Stamp++;
                            _Reading.Clear();
                            List = before;
                        }

                        _Context.ShowError(errorTitle, error);
                    }
                    else
                    {
                        done?.Invoke();
                    }

                    ScheduleReload(true);
                });
            });
        }

        private FolderList Refiled(ConversationMoveRequest request)
        {
            List<Conversation> items = List.Unfiled.Items.Select(c =>
            {
                if (!request.ConversationIds.Contains(c.Id)) return c;
                Conversation copy = ConversationFolderLogic.Copy(c);
                copy.FolderId = request.FolderId;
                return copy;
            }).ToList();
            return List.WithPart(null, new ConversationPart(items, List.Unfiled.More));
        }

        private List<ConversationFolder> WithToggles(IEnumerable<ConversationFolder> folders)
        {
            return folders.Select(f =>
            {
                if (!_Toggled.TryGetValue(f.Id, out bool collapsed) || f.Collapsed == collapsed) return f;
                ConversationFolder copy = ConversationFolderLogic.Copy(f);
                copy.Collapsed = collapsed;
                return copy;
            }).ToList();
        }

        private ConversationEnumerateQuery Query(int size)
        {
            ConversationEnumerateQuery query = new ConversationEnumerateQuery();
            query.MaxResults = size;
            query.Search = _Ask.Query.Length > 0 ? _Ask.Query : null;
            query.IncludeArchived = _Ask.IncludeArchived;
            query.EmployeeId = _Ask.Executives.ActiveId;
            return query;
        }

        private static int SizeOf(ConversationPart? part)
        {
            return Math.Clamp(part?.Items.Count ?? 0, AskController.ThreadPageSize, ConversationFolder.MaxConversations);
        }

        private static bool HasMore(EnumerationResult<Conversation>? page)
        {
            return !String.IsNullOrEmpty(page?.ContinuationToken);
        }

        private List<Conversation> Incoming(EnumerationResult<Conversation>? page)
        {
            List<Conversation> incoming = page?.Objects ?? new List<Conversation>();
            ClearOpenUnread(incoming);
            return incoming;
        }

        private void ClearOpenUnread(IEnumerable<Conversation> conversations)
        {
            string? openId = _Ask.Conversation.ConversationId;
            foreach (Conversation conversation in conversations)
            {
                if (conversation.Id == openId) conversation.UnreadCount = 0;
            }
        }

        private void Failed(ArmadaApiException ex)
        {
            Loading = false;
            Error = String.IsNullOrEmpty(ex.Message) ? "Failed to load conversations." : ex.Message;
        }

        private void ToastFailure()
        {
            _Context.Notifications.Toast(NotificationSeverityEnum.Error, _Context.Loc.T("Failed to load conversations."));
        }

        #endregion
    }
}
