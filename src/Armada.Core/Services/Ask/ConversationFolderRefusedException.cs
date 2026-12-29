namespace Armada.Core.Services.Ask
{
    /// <summary>
    /// A change of folders of conversations that the state of the tree does not allow. REST and MCP answer it as a conflict
    /// with <see cref="OrganizationRefusedException.Code"/>.
    /// </summary>
    public sealed class ConversationFolderRefusedException : OrganizationRefusedException
    {
        /// <summary>
        /// The move would put a folder into itself or into its own branch.
        /// </summary>
        public const string CycleCode = "FolderCycle";

        /// <summary>
        /// The tree would pass <see cref="Models.ConversationFolder.MaxDepth"/> levels.
        /// </summary>
        public const string TooDeepCode = "FolderTooDeep";

        /// <summary>
        /// The person has <see cref="Models.ConversationFolder.MaxFolders"/> folders with the executive already.
        /// </summary>
        public const string TooManyCode = "TooManyFolders";

        /// <summary>
        /// The folder would hold more than <see cref="Models.ConversationFolder.MaxConversations"/> conversations.
        /// </summary>
        public const string FullCode = "FolderFull";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">One of the codes of this class.</param>
        /// <param name="message">What was refused, for a person.</param>
        public ConversationFolderRefusedException(string code, string message) : base(code, message)
        {
        }
    }
}
