namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The folders of one person as a tree: order, levels, branches, totals, and which moves are allowed. Pure and in memory.
    /// A folder whose parent is missing or belongs to another executive, or that is part of a loop, stands at the top level.
    /// Not thread safe.
    /// </summary>
    internal sealed class ConversationFolderTree
    {
        private readonly Dictionary<string, ConversationFolder> _ById = new Dictionary<string, ConversationFolder>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<ConversationFolder>> _Children = new Dictionary<string, List<ConversationFolder>>(StringComparer.Ordinal);
        private readonly List<ConversationFolder> _Ordered = new List<ConversationFolder>();

        /// <summary>
        /// The folders in tree order: each one is followed by everything below it.
        /// </summary>
        internal IReadOnlyList<ConversationFolder> Ordered => _Ordered;

        /// <summary>
        /// Instantiate. Sets ParentFolderId to the parent the tree uses, Depth and TotalFolders of each folder.
        /// </summary>
        internal ConversationFolderTree(IEnumerable<ConversationFolder> folders)
        {
            ArgumentNullException.ThrowIfNull(folders);
            foreach (ConversationFolder folder in folders) _ById[folder.Id] = folder;
            foreach (ConversationFolder orphan in _ById.Values.Where(f => StoredParent(f) == null || IsOnLoop(f)).ToList()) orphan.ParentFolderId = null;
            foreach (IGrouping<string, ConversationFolder> siblings in _ById.Values.GroupBy(f => Key(f.EmployeeId, f.ParentFolderId), StringComparer.Ordinal))
                _Children[siblings.Key] = siblings.OrderBy(f => f.Position).ThenByDescending(f => f.Id, StringComparer.Ordinal).ToList();
            foreach (string? employee in _ById.Values.Select(f => f.EmployeeId).Distinct(StringComparer.Ordinal).OrderBy(e => e, StringComparer.Ordinal))
                foreach (ConversationFolder top in Children(employee, null)) Place(top, 1);
        }

        /// <summary>
        /// A folder, or null.
        /// </summary>
        internal ConversationFolder? Find(string? id)
        {
            return !String.IsNullOrEmpty(id) && _ById.TryGetValue(id, out ConversationFolder? folder) ? folder : null;
        }

        /// <summary>
        /// The folders directly in a parent, or at the top level of an executive, in order.
        /// </summary>
        internal IReadOnlyList<ConversationFolder> Children(string? employeeId, string? parentId)
        {
            return _Children.TryGetValue(Key(employeeId, parentId), out List<ConversationFolder>? children) ? children : new List<ConversationFolder>();
        }

        /// <summary>
        /// A folder and everything below it, deepest first.
        /// </summary>
        internal List<ConversationFolder> BranchDeepestFirst(ConversationFolder folder)
        {
            int from = _Ordered.IndexOf(folder);
            List<ConversationFolder> branch = _Ordered.GetRange(from, folder.TotalFolders + 1);
            branch.Reverse();
            return branch;
        }

        /// <summary>
        /// Whether a folder is another one or somewhere below it.
        /// </summary>
        internal bool IsWithin(ConversationFolder folder, ConversationFolder branch)
        {
            for (ConversationFolder? at = folder; at != null; at = Find(at.ParentFolderId))
                if (ReferenceEquals(at, branch)) return true;
            return false;
        }

        /// <summary>
        /// Throw when a branch of a height cannot stand in a parent.
        /// </summary>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the tree would get too deep.</exception>
        internal void RequireDepth(ConversationFolder? parent, int height)
        {
            if ((parent?.Depth ?? 0) + height > ConversationFolder.MaxDepth)
                throw new ConversationFolderRefusedException(ConversationFolderRefusedException.TooDeepCode, "Folders can be nested " + ConversationFolder.MaxDepth + " levels deep.");
        }

        /// <summary>
        /// Throw when a folder cannot move into a parent (null for the top level).
        /// </summary>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the move would make a loop, or a tree that is too deep.</exception>
        internal void RequireMove(ConversationFolder folder, ConversationFolder? parent)
        {
            if (parent != null && IsWithin(parent, folder))
                throw new ConversationFolderRefusedException(ConversationFolderRefusedException.CycleCode, "A folder cannot be moved into itself or into a folder below it.");
            int height = BranchDeepestFirst(folder).Max(f => f.Depth) - folder.Depth + 1;
            RequireDepth(parent, height);
        }

        /// <summary>
        /// Fill the counts of every folder from what lies directly in each.
        /// </summary>
        internal void ApplyCounts(IEnumerable<ConversationFolderCount> counts)
        {
            ArgumentNullException.ThrowIfNull(counts);
            foreach (ConversationFolderCount count in counts)
            {
                ConversationFolder? folder = Find(count.FolderId);
                if (folder == null) continue;
                folder.ConversationCount = count.Conversations;
                for (ConversationFolder? at = folder; at != null; at = Find(at.ParentFolderId))
                {
                    at.TotalConversations += count.Conversations;
                    at.TotalUnread += count.Unread;
                    at.TotalArchived += count.Archived;
                    at.TotalPinned += count.Pinned;
                }
            }
        }

        private static string Key(string? employeeId, string? parentId)
        {
            return parentId ?? "top:" + employeeId;
        }

        private ConversationFolder? StoredParent(ConversationFolder folder)
        {
            ConversationFolder? parent = Find(folder.ParentFolderId);
            return parent != null && String.Equals(parent.EmployeeId, folder.EmployeeId, StringComparison.Ordinal) ? parent : null;
        }

        private bool IsOnLoop(ConversationFolder folder)
        {
            ConversationFolder? at = StoredParent(folder);
            for (int steps = 0; at != null && steps < _ById.Count; steps++)
            {
                if (ReferenceEquals(at, folder)) return true;
                at = StoredParent(at);
            }

            return false;
        }

        private void Place(ConversationFolder folder, int depth)
        {
            folder.Depth = depth;
            int at = _Ordered.Count;
            _Ordered.Add(folder);
            foreach (ConversationFolder child in Children(folder.EmployeeId, folder.Id)) Place(child, depth + 1);
            folder.TotalFolders = _Ordered.Count - at - 1;
        }
    }
}
