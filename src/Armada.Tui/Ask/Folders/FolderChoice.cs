namespace Armada.Tui.Ask.Folders
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// One folder of the "move to folder" picker.
    /// </summary>
    public sealed class FolderChoice
    {
        /// <summary>
        /// The folder.
        /// </summary>
        public ConversationFolder Folder { get; }

        /// <summary>
        /// Its path, such as "Release 2.1 / Docs".
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Why it cannot be chosen, or null.
        /// </summary>
        public FolderDropRefusalEnum? Refused { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="folder">Folder.</param>
        /// <param name="path">Path.</param>
        /// <param name="refused">Why it cannot be chosen, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folder"/> or <paramref name="path"/> is null.</exception>
        public FolderChoice(ConversationFolder folder, string path, FolderDropRefusalEnum? refused)
        {
            Folder = folder ?? throw new ArgumentNullException(nameof(folder));
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Refused = refused;
        }
    }
}
