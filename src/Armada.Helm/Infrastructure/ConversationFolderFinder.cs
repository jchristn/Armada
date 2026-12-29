namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Tui.Ask.Folders;

    /// <summary>
    /// Finds the conversation folder a person names on the command line, by id or by path. Thread-safe (stateless).
    /// </summary>
    public static class ConversationFolderFinder
    {
        #region Public-Methods

        /// <summary>
        /// Find a folder. An exact path wins over one that differs in case.
        /// </summary>
        /// <param name="folders">Every folder of the executive.</param>
        /// <param name="idOrPath">Id, or path such as "Release 2.1/Docs". Spaces around a slash do not matter.</param>
        /// <param name="executive">The executive, for the error text.</param>
        /// <returns>The folder.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no folder fits, or several do.</exception>
        public static ConversationFolder Find(IReadOnlyList<ConversationFolder> folders, string idOrPath, Employee executive)
        {
            ArgumentNullException.ThrowIfNull(folders);
            ArgumentNullException.ThrowIfNull(idOrPath);
            ArgumentNullException.ThrowIfNull(executive);
            ConversationFolder? byId = ConversationFolderLogic.FindFolder(folders, idOrPath.Trim());
            if (byId != null) return byId;
            string wanted = Normalize(idOrPath);
            List<ConversationFolder> found = Matching(folders, wanted, StringComparison.Ordinal);
            if (found.Count == 0) found = Matching(folders, wanted, StringComparison.OrdinalIgnoreCase);
            if (found.Count == 1) return found[0];
            if (found.Count == 0) throw new ArgumentException("No folder of " + executive.Name + " is \"" + idOrPath + "\". Give its id or its whole path, such as \"Release 2.1/Docs\". List them with: armada executive folders list " + executive.Id);
            throw new ArgumentException("Several folders of " + executive.Name + " are \"" + idOrPath + "\". Give the id of one: " + String.Join(", ", found.Select(f => f.Id)));
        }

        #endregion

        #region Private-Methods

        private static List<ConversationFolder> Matching(IReadOnlyList<ConversationFolder> folders, string wanted, StringComparison comparison)
        {
            return wanted.Length == 0 ? new List<ConversationFolder>() : folders.Where(f => String.Equals(Normalize(ConversationFolderLogic.FolderPath(folders, f.Id)), wanted, comparison)).ToList();
        }

        private static string Normalize(string path)
        {
            return String.Join("/", path.Split('/').Select(p => p.Trim())).Trim('/');
        }

        #endregion
    }
}
