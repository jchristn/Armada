namespace Armada.Tui.Ask.Folders
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The folders and the conversations read so far. A change makes a new list, so the one before it can be put back when the
    /// server refuses.
    /// </summary>
    public sealed class FolderList
    {
        /// <summary>
        /// The key of the conversations outside folders in <see cref="Parts"/>.
        /// </summary>
        public const string UnfiledKey = "";

        /// <summary>
        /// Folders in tree order: each one is followed by what is below it.
        /// </summary>
        public IReadOnlyList<ConversationFolder> Folders { get; }

        /// <summary>
        /// By folder id, and <see cref="UnfiledKey"/>. A folder that was never opened has no entry.
        /// </summary>
        public IReadOnlyDictionary<string, ConversationPart> Parts { get; }

        /// <summary>
        /// The conversations outside folders; empty before they are read.
        /// </summary>
        public ConversationPart Unfiled
        {
            get { return Part(UnfiledKey) ?? new ConversationPart(); }
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="folders">Folders in tree order, or null for none.</param>
        /// <param name="parts">Conversations read, or null for none.</param>
        public FolderList(IEnumerable<ConversationFolder>? folders = null, IReadOnlyDictionary<string, ConversationPart>? parts = null)
        {
            Folders = folders?.ToList() ?? new List<ConversationFolder>();
            Parts = parts ?? new Dictionary<string, ConversationPart>(StringComparer.Ordinal);
        }

        /// <summary>
        /// What was read of one folder.
        /// </summary>
        /// <param name="folderId">Folder id, or null or empty for the conversations outside folders.</param>
        /// <returns>The part, or null when it was not read.</returns>
        public ConversationPart? Part(string? folderId)
        {
            return Parts.TryGetValue(folderId ?? UnfiledKey, out ConversationPart? part) ? part : null;
        }

        /// <summary>
        /// This list with other folders.
        /// </summary>
        /// <param name="folders">Folders in tree order.</param>
        /// <returns>New list.</returns>
        public FolderList WithFolders(IEnumerable<ConversationFolder> folders)
        {
            return new FolderList(folders, Parts);
        }

        /// <summary>
        /// This list with one part replaced or, with null, left out.
        /// </summary>
        /// <param name="folderId">Folder id, or null or empty for the conversations outside folders.</param>
        /// <param name="part">New part, or null.</param>
        /// <returns>New list.</returns>
        public FolderList WithPart(string? folderId, ConversationPart? part)
        {
            Dictionary<string, ConversationPart> parts = new Dictionary<string, ConversationPart>(Parts, StringComparer.Ordinal);
            if (part == null) parts.Remove(folderId ?? UnfiledKey);
            else parts[folderId ?? UnfiledKey] = part;
            return new FolderList(Folders, parts);
        }
    }
}
