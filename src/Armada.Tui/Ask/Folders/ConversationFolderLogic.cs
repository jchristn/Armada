namespace Armada.Tui.Ask.Folders
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Folders of conversations, without any screen: the rows of the list, which moves are allowed, what to send for one, and
    /// the list as it is after it. A copy of the dashboard's <c>lib/conversationFolders.ts</c>, with the same test cases.
    /// Thread-safe (stateless); lists that come in are not changed.
    /// </summary>
    public static class ConversationFolderLogic
    {
        #region Public-Methods

        /// <summary>
        /// The rows on screen, top to bottom. In a folder, subfolders stand above conversations.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="opened">Folders that are open for now only, or null.</param>
        /// <param name="executiveIds">With several executives: their ids in order. Folders then stand under the heading of
        /// their executive, and the conversations outside folders under a heading of their own. Null for no headings.</param>
        /// <returns>Rows.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="list"/> is null.</exception>
        public static List<FolderListRow> BuildRows(FolderList list, IReadOnlySet<string>? opened = null, IReadOnlyList<string>? executiveIds = null)
        {
            ArgumentNullException.ThrowIfNull(list);
            List<FolderListRow> rows = new List<FolderListRow>();
            List<ConversationFolder> top = ChildFolders(list.Folders, null);
            if (executiveIds == null || top.Count == 0)
            {
                foreach (ConversationFolder folder in top) AddFolder(rows, list, opened, folder, 1);
            }
            else
            {
                IEnumerable<string> known = executiveIds.Concat(top.Select(f => f.EmployeeId ?? "")).Distinct(StringComparer.Ordinal);
                foreach (string executiveId in known)
                {
                    List<ConversationFolder> own = top.Where(f => (f.EmployeeId ?? "") == executiveId).ToList();
                    if (own.Count == 0) continue;
                    rows.Add(new FolderListRow(FolderListRowKindEnum.Heading, "heading:" + executiveId, 1) { EmployeeId = executiveId });
                    foreach (ConversationFolder folder in own) AddFolder(rows, list, opened, folder, 1);
                }

                if (list.Unfiled.Items.Count > 0) rows.Add(new FolderListRow(FolderListRowKindEnum.Heading, "heading:", 1));
            }

            AddPart(rows, list, null, 1);
            return rows;
        }

        /// <summary>
        /// The folders directly in a parent, in order. One whose parent is not in the list stands at the top.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="parentId">Parent, or null for the top level.</param>
        /// <returns>Folders.</returns>
        public static List<ConversationFolder> ChildFolders(IReadOnlyList<ConversationFolder> folders, string? parentId)
        {
            return folders.Where(f => ParentOf(folders, f) == parentId).OrderBy(f => f.Position).ToList();
        }

        /// <summary>
        /// Find a folder.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="id">Folder id, or null.</param>
        /// <returns>The folder, or null.</returns>
        public static ConversationFolder? FindFolder(IReadOnlyList<ConversationFolder> folders, string? id)
        {
            return String.IsNullOrEmpty(id) ? null : folders.FirstOrDefault(f => f.Id == id);
        }

        /// <summary>
        /// A folder and the ones around it, the top one first.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="id">Folder id, or null.</param>
        /// <returns>Folders.</returns>
        public static List<ConversationFolder> FolderChain(IReadOnlyList<ConversationFolder> folders, string? id)
        {
            List<ConversationFolder> chain = new List<ConversationFolder>();
            for (ConversationFolder? at = FindFolder(folders, id); at != null && !chain.Contains(at); at = FindFolder(folders, at.ParentFolderId)) chain.Insert(0, at);
            return chain;
        }

        /// <summary>
        /// The path of a folder, such as "Release 2.1 / Docs".
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="id">Folder id, or null.</param>
        /// <returns>Path, or empty.</returns>
        public static string FolderPath(IReadOnlyList<ConversationFolder> folders, string? id)
        {
            return String.Join(" / ", FolderChain(folders, id).Select(f => f.Name));
        }

        /// <summary>
        /// Whether a folder is a branch or in it.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="id">Folder id, or null.</param>
        /// <param name="branchId">Top folder of the branch.</param>
        /// <returns>True when it is.</returns>
        public static bool IsWithinFolder(IReadOnlyList<ConversationFolder> folders, string? id, string branchId)
        {
            return FolderChain(folders, id).Any(f => f.Id == branchId);
        }

        /// <summary>
        /// The folder to mark for the open conversation: the outermost closed one around it, or null when its row is on screen.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <param name="folderId">Folder of the conversation, or null.</param>
        /// <returns>Folder, or null.</returns>
        public static ConversationFolder? VisibleFolderOf(IReadOnlyList<ConversationFolder> folders, string? folderId)
        {
            return FolderChain(folders, folderId).FirstOrDefault(f => f.Collapsed);
        }

        /// <summary>
        /// What a drop does, or why it is not accepted. The server checks the same again.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="item">What is dropped.</param>
        /// <param name="target">Where.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static FolderDropPlan PlanDrop(FolderList list, FolderDragItem item, FolderDropTarget target)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(target);
            return item.FolderId != null ? PlanFolderDrop(list, item.FolderId, target) : PlanConversationDrop(list, item.ConversationIds, target);
        }

        /// <summary>
        /// The move that takes a row one place up or down among its siblings.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="item">A folder, or one conversation.</param>
        /// <param name="up">True for up.</param>
        /// <returns>The move, or null when there is no place to go.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static FolderMove? PlanStep(FolderList list, FolderDragItem item, bool up)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(item);
            if (item.FolderId != null)
            {
                ConversationFolder? folder = FindFolder(list.Folders, item.FolderId);
                if (folder == null) return null;
                string? parentId = ParentOf(list.Folders, folder);
                string? next = BeforeAfterStep(ChildFolders(list.Folders, parentId).Where(f => f.EmployeeId == folder.EmployeeId).Select(f => f.Id).ToList(), folder.Id, up);
                return next == null ? null : new FolderMove(folder.Id, parentId, next);
            }

            string id = item.ConversationIds.FirstOrDefault() ?? "";
            Conversation? conversation = FindConversation(list, id);
            string? folderId = conversation != null ? FiledIn(list, conversation) : null;
            ConversationPart? part = folderId != null ? list.Part(folderId) : null;
            if (part == null) return null;
            List<string> ids = part.Items.Select(c => c.Id).ToList();
            // The last row that is read is not the last of the folder while there are more.
            if (!up && part.More && ids.IndexOf(id) >= ids.Count - 2) return null;
            string? before = BeforeAfterStep(ids, id, up);
            return before == null ? null : new FolderMove(new ConversationMoveRequest { ConversationIds = new List<string> { id }, FolderId = folderId, BeforeConversationId = before });
        }

        /// <summary>
        /// Every folder for the "move to folder" picker, in tree order.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="item">What moves.</param>
        /// <returns>Choices.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="list"/> is null.</exception>
        public static List<FolderChoice> FolderChoices(FolderList list, FolderDragItem item)
        {
            ArgumentNullException.ThrowIfNull(list);
            return list.Folders.Select(f => new FolderChoice(f, FolderPath(list.Folders, f.Id), PlanDrop(list, item, new FolderDropTarget(FolderDropTargetKindEnum.Into, f.Id)).Refused)).ToList();
        }

        /// <summary>
        /// The list as it will be after a move, to show at once. Read the folders again when the server has answered.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="move">Move.</param>
        /// <returns>New list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static FolderList ApplyMove(FolderList list, FolderMove move)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(move);
            return move.Conversations != null ? ApplyConversationMove(list, move.Conversations) : ApplyFolderPlace(list, move);
        }

        /// <summary>
        /// Sort folders into tree order and set their levels and the number of folders below them.
        /// </summary>
        /// <param name="folders">Folders.</param>
        /// <returns>New list.</returns>
        public static List<ConversationFolder> TreeOrder(IReadOnlyList<ConversationFolder> folders)
        {
            List<ConversationFolder> ordered = new List<ConversationFolder>();
            AddBranch(ordered, folders, null, 1);
            return ordered;
        }

        /// <summary>
        /// Find a conversation in every part that is read.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="id">Conversation id.</param>
        /// <returns>The conversation, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="list"/> is null.</exception>
        public static Conversation? FindConversation(FolderList list, string id)
        {
            ArgumentNullException.ThrowIfNull(list);
            return list.Parts.Values.SelectMany(p => p.Items).FirstOrDefault(c => c.Id == id);
        }

        /// <summary>
        /// The folder a conversation is in; one whose folder no longer exists counts as outside folders.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="conversation">Conversation.</param>
        /// <returns>Folder id, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? FiledIn(FolderList list, Conversation conversation)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(conversation);
            return FindFolder(list.Folders, conversation.FolderId)?.Id;
        }

        /// <summary>
        /// Fold a changed conversation (<c>conversation.changed</c>) into the list: it stands in the part of its folder, in the
        /// order of that folder, or by date outside folders. An archived one leaves unless archived ones are shown. The counts of
        /// folders come from the server: read the folders again when the conversation is in one.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="changed">The conversation as it is now, with its folder, or none.</param>
        /// <param name="includeArchived">Whether archived ones are shown.</param>
        /// <param name="openId">The open conversation, whose unread count stays zero, or null.</param>
        /// <param name="employeeId">The executive whose conversations are listed, or null for all.</param>
        /// <returns>New list, or the same one when the conversation is with another executive.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="list"/> or <paramref name="changed"/> is null.</exception>
        public static FolderList ApplyConversation(FolderList list, Conversation changed, bool includeArchived, string? openId = null, string? employeeId = null)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(changed);
            if (!String.IsNullOrEmpty(employeeId) && !String.IsNullOrEmpty(changed.EmployeeId) && changed.EmployeeId != employeeId) return list;
            bool known = FindConversation(list, changed.Id) != null;
            if (changed.Id == openId) changed.UnreadCount = 0;
            string? folderId = FiledIn(list, changed);
            FolderList without = RemoveConversations(list, new[] { changed.Id });
            ConversationPart? part = without.Part(folderId);
            if (part == null || (changed.Archived && !includeArchived)) return without;
            if (folderId == null) return without.WithPart(null, new ConversationPart(AskThreadListLogic.Sort(part.Items.Append(changed)), part.More));
            List<Conversation> items = part.Items.ToList();
            int at = items.FindIndex(c => c.FolderPosition > changed.FolderPosition);
            // Past what has been read, it comes with its page.
            if (at < 0 && part.More && !known) return without;
            items.Insert(at < 0 ? items.Count : at, changed);
            return without.WithPart(folderId, new ConversationPart(items, part.More));
        }

        /// <summary>
        /// Take conversations out of the list after a delete.
        /// </summary>
        /// <param name="list">List.</param>
        /// <param name="ids">Conversation ids.</param>
        /// <returns>New list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static FolderList RemoveConversations(FolderList list, IEnumerable<string> ids)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(ids);
            HashSet<string> gone = new HashSet<string>(ids, StringComparer.Ordinal);
            Dictionary<string, ConversationPart> parts = new Dictionary<string, ConversationPart>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, ConversationPart> part in list.Parts)
                parts[part.Key] = new ConversationPart(part.Value.Items.Where(c => !gone.Contains(c.Id)).ToList(), part.Value.More);
            return new FolderList(list.Folders, parts);
        }

        /// <summary>
        /// Whether an error of the folder list says that the Admiral is older than folders.
        /// </summary>
        /// <param name="error">Error.</param>
        /// <returns>True when it has no folders.</returns>
        public static bool IsWithoutFolders(Exception? error)
        {
            return error is ArmadaApiException api && api.StatusCode == 404;
        }

        /// <summary>
        /// Delete a folder and everything in it, one request at a time. Stops when it is gone, or when a request deletes nothing
        /// more.
        /// </summary>
        /// <param name="request">One request.</param>
        /// <param name="progress">Gets the conversations deleted so far and those left, or null.</param>
        /// <returns>The last answer, with everything that was deleted counted.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the server answers nothing.</exception>
        public static async Task<ConversationFolderDeleteResult> DeleteWholeFolderAsync(Func<Task<ConversationFolderDeleteResult?>> request, Action<int, int>? progress = null)
        {
            ArgumentNullException.ThrowIfNull(request);
            int folders = 0;
            int conversations = 0;
            while (true)
            {
                ConversationFolderDeleteResult part = await request().ConfigureAwait(false) ?? throw new InvalidOperationException("The server returned no result.");
                bool stuck = part.DeletedFolders + part.DeletedConversations == 0;
                folders += part.DeletedFolders;
                conversations += part.DeletedConversations;
                if (part.Complete || stuck)
                {
                    part.DeletedFolders = folders;
                    part.DeletedConversations = conversations;
                    return part;
                }

                progress?.Invoke(conversations, part.RemainingConversations);
            }
        }

        #endregion

        #region Private-Methods

        private static string? ParentOf(IReadOnlyList<ConversationFolder> folders, ConversationFolder folder)
        {
            return FindFolder(folders, folder.ParentFolderId)?.Id;
        }

        private static void AddFolder(List<FolderListRow> rows, FolderList list, IReadOnlySet<string>? opened, ConversationFolder folder, int depth)
        {
            bool expanded = !folder.Collapsed || (opened != null && opened.Contains(folder.Id));
            rows.Add(new FolderListRow(FolderListRowKindEnum.Folder, folder.Id, depth) { Folder = folder, Expanded = expanded, FolderId = ParentOf(list.Folders, folder) });
            if (!expanded) return;
            foreach (ConversationFolder child in ChildFolders(list.Folders, folder.Id)) AddFolder(rows, list, opened, child, depth + 1);
            AddPart(rows, list, folder.Id, depth + 1);
        }

        private static void AddPart(List<FolderListRow> rows, FolderList list, string? folderId, int depth)
        {
            ConversationPart? part = list.Part(folderId);
            if (part == null)
            {
                if (folderId != null) rows.Add(new FolderListRow(FolderListRowKindEnum.Loading, "loading:" + folderId, depth) { FolderId = folderId });
                return;
            }

            foreach (Conversation conversation in part.Items) rows.Add(new FolderListRow(FolderListRowKindEnum.Conversation, conversation.Id, depth) { Conversation = conversation, FolderId = folderId });
            if (part.More) rows.Add(new FolderListRow(FolderListRowKindEnum.More, "more:" + (folderId ?? FolderList.UnfiledKey), depth) { FolderId = folderId });
            else if (folderId != null && part.Items.Count == 0 && ChildFolders(list.Folders, folderId).Count == 0) rows.Add(new FolderListRow(FolderListRowKindEnum.Empty, "empty:" + folderId, depth) { FolderId = folderId });
        }

        private static FolderDropPlan PlanConversationDrop(FolderList list, IReadOnlyList<string> ids, FolderDropTarget target)
        {
            FolderDropPlan nothing = new FolderDropPlan(FolderDropRefusalEnum.Nothing);
            if (ids.Count == 0 || target.Kind == FolderDropTargetKindEnum.BeforeFolder || target.Kind == FolderDropTargetKindEnum.LastFolder) return nothing;
            List<Conversation?> known = ids.Select(id => FindConversation(list, id)).ToList();
            if (target.Kind == FolderDropTargetKindEnum.Unfiled)
            {
                if (known.All(c => c != null && FiledIn(list, c) == null)) return nothing;
                return new FolderDropPlan(new FolderMove(new ConversationMoveRequest { ConversationIds = ids.ToList(), FolderId = null }));
            }

            ConversationFolder? folder = FindFolder(list.Folders, target.FolderId);
            if (folder == null) return nothing;
            if (known.Any(c => !String.IsNullOrEmpty(c?.EmployeeId) && c.EmployeeId != folder.EmployeeId)) return new FolderDropPlan(FolderDropRefusalEnum.OtherExecutive);
            ConversationMoveRequest request = new ConversationMoveRequest { ConversationIds = ids.ToList(), FolderId = folder.Id };
            ConversationPart? part = list.Part(folder.Id);
            List<Conversation> items = part?.Items.ToList() ?? new List<Conversation>();
            if (target.Kind == FolderDropTargetKindEnum.EndOfFolder) request.BeforeConversationId = "";
            if (target.Kind == FolderDropTargetKindEnum.BeforeConversation)
            {
                // The row it was dropped on may be one of those that move: the place is then in front of the next one that stays.
                int from = items.FindIndex(c => c.Id == target.ConversationId);
                if (from < 0) return nothing;
                Conversation? next = items.Skip(from).FirstOrDefault(c => !ids.Contains(c.Id));
                if (next == null && part!.More) return nothing;
                request.BeforeConversationId = next?.Id ?? "";
            }

            FolderMove move = new FolderMove(request);
            if (known.All(c => c != null) && items.Count > 0)
            {
                IReadOnlyList<Conversation> after = ApplyMove(list, move).Part(folder.Id)!.Items;
                if (after.Select(c => c.Id).SequenceEqual(items.Select(c => c.Id))) return nothing;
            }

            return new FolderDropPlan(move);
        }

        private static FolderDropPlan PlanFolderDrop(FolderList list, string id, FolderDropTarget target)
        {
            FolderDropPlan nothing = new FolderDropPlan(FolderDropRefusalEnum.Nothing);
            ConversationFolder? folder = FindFolder(list.Folders, id);
            if (folder == null) return nothing;
            string? parentId;
            string beforeId = "";
            if (target.Kind == FolderDropTargetKindEnum.BeforeFolder)
            {
                ConversationFolder? next = FindFolder(list.Folders, target.FolderId);
                if (next == null || next.Id == id) return nothing;
                if (next.EmployeeId != folder.EmployeeId) return new FolderDropPlan(FolderDropRefusalEnum.OtherExecutive);
                parentId = ParentOf(list.Folders, next);
                beforeId = next.Id;
            }
            else if (target.Kind == FolderDropTargetKindEnum.LastFolder)
            {
                parentId = target.FolderId;
            }
            else if (target.Kind == FolderDropTargetKindEnum.Unfiled)
            {
                parentId = null;
            }
            else
            {
                parentId = target.FolderId;
                beforeId = ChildFolders(list.Folders, parentId).FirstOrDefault(f => f.Id != id)?.Id ?? "";
            }

            ConversationFolder? parent = FindFolder(list.Folders, parentId);
            if (parent != null && parent.EmployeeId != folder.EmployeeId) return new FolderDropPlan(FolderDropRefusalEnum.OtherExecutive);
            if (parentId != null && IsWithinFolder(list.Folders, parentId, id)) return new FolderDropPlan(FolderDropRefusalEnum.OwnBranch);
            if (FolderChain(list.Folders, parentId).Count + BranchHeight(list.Folders, id) > ConversationFolder.MaxDepth) return new FolderDropPlan(FolderDropRefusalEnum.TooDeep);
            string? current = ParentOf(list.Folders, folder);
            List<ConversationFolder> siblings = ChildFolders(list.Folders, current).Where(f => f.EmployeeId == folder.EmployeeId).ToList();
            string nextNow = siblings.ElementAtOrDefault(siblings.IndexOf(folder) + 1)?.Id ?? "";
            if (current == parentId && nextNow == beforeId) return nothing;
            return new FolderDropPlan(new FolderMove(id, parentId, beforeId));
        }

        // The levels a folder and everything below it take.
        private static int BranchHeight(IReadOnlyList<ConversationFolder> folders, string id)
        {
            return 1 + ChildFolders(folders, id).Select(f => BranchHeight(folders, f.Id)).DefaultIfEmpty(0).Max();
        }

        private static string? BeforeAfterStep(List<string> ids, string id, bool up)
        {
            int at = ids.IndexOf(id);
            if (at < 0) return null;
            if (up) return at == 0 ? null : ids[at - 1];
            return at == ids.Count - 1 ? null : ids.ElementAtOrDefault(at + 2) ?? "";
        }

        private static FolderList ApplyFolderPlace(FolderList list, FolderMove move)
        {
            ConversationFolder? folder = FindFolder(list.Folders, move.FolderId);
            if (folder == null) return list;
            string? parentId = String.IsNullOrEmpty(move.Folder!.ParentFolderId) ? null : move.Folder.ParentFolderId;
            List<string> siblings = ChildFolders(list.Folders, parentId).Where(f => f.Id != folder.Id).Select(f => f.Id).ToList();
            int at = siblings.IndexOf(move.Folder.BeforeFolderId ?? "");
            siblings.Insert(at < 0 ? siblings.Count : at, folder.Id);
            List<ConversationFolder> moved = new List<ConversationFolder>();
            foreach (ConversationFolder each in list.Folders)
            {
                int place = siblings.IndexOf(each.Id);
                if (place < 0)
                {
                    moved.Add(each);
                    continue;
                }

                ConversationFolder copy = Copy(each);
                copy.Position = place;
                if (each.Id == folder.Id) copy.ParentFolderId = parentId;
                moved.Add(copy);
            }

            return list.WithFolders(TreeOrder(moved));
        }

        private static FolderList ApplyConversationMove(FolderList list, ConversationMoveRequest request)
        {
            string? folderId = String.IsNullOrEmpty(request.FolderId) ? null : request.FolderId;
            List<Conversation> moved = request.ConversationIds.Select(id => FindConversation(list, id)).OfType<Conversation>().ToList();
            FolderList after = RemoveConversations(list, request.ConversationIds);
            ConversationPart? target = after.Part(folderId);
            List<Conversation> filed = moved.Select(c =>
            {
                Conversation copy = Copy(c);
                copy.FolderId = folderId;
                return copy;
            }).ToList();
            if (target != null && folderId == null)
            {
                after = after.WithPart(null, new ConversationPart(AskThreadListLogic.Sort(target.Items.Concat(filed)), target.More));
            }
            else if (target != null)
            {
                List<Conversation> items = target.Items.ToList();
                int at = request.BeforeConversationId == null ? 0 : request.BeforeConversationId.Length == 0 ? items.Count : Math.Max(0, items.FindIndex(c => c.Id == request.BeforeConversationId));
                // The end of a folder that is not read to its end is not on screen.
                if (request.BeforeConversationId != "" || !target.More) items.InsertRange(at, filed);
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].FolderPosition == i) continue;
                    Conversation copy = Copy(items[i]);
                    copy.FolderPosition = i;
                    items[i] = copy;
                }

                after = after.WithPart(folderId, new ConversationPart(items, target.More));
            }

            List<ConversationFolder> folders = list.Folders.ToList();
            foreach (Conversation conversation in moved)
            {
                Count(folders, FiledIn(list, conversation), conversation, -1);
                Count(folders, folderId, conversation, 1);
            }

            return after.WithFolders(folders);
        }

        private static void Count(List<ConversationFolder> folders, string? folderId, Conversation conversation, int by)
        {
            int open = conversation.Archived ? 0 : by;
            foreach (ConversationFolder around in FolderChain(folders, folderId))
            {
                ConversationFolder copy = Copy(around);
                if (around.Id == folderId) copy.ConversationCount += open;
                copy.TotalConversations += open;
                copy.TotalUnread += open * conversation.UnreadCount;
                copy.TotalArchived += conversation.Archived ? by : 0;
                copy.TotalPinned += conversation.Pinned ? by : 0;
                folders[folders.IndexOf(around)] = copy;
            }
        }

        private static void AddBranch(List<ConversationFolder> ordered, IReadOnlyList<ConversationFolder> folders, string? parentId, int depth)
        {
            foreach (ConversationFolder folder in ChildFolders(folders, parentId))
            {
                int at = ordered.Count;
                ordered.Add(folder);
                AddBranch(ordered, folders, folder.Id, depth + 1);
                ConversationFolder copy = Copy(folder);
                copy.Depth = depth;
                copy.TotalFolders = ordered.Count - at - 1;
                ordered[at] = copy;
            }
        }

        internal static T Copy<T>(T value) where T : class
        {
            return ArmadaJson.Deserialize<T>(ArmadaJson.Serialize(value)) ?? throw new InvalidOperationException("A record could not be copied.");
        }

        #endregion
    }
}
