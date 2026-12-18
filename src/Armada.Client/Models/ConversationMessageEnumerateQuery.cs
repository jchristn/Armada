namespace Armada.Client.Models
{
    using System;

    /// <summary>
    /// Query for one page of conversation messages.
    /// </summary>
    public class ConversationMessageEnumerateQuery
    {
        #region Public-Members

        /// <summary>
        /// Return messages before this sequence, or null for the newest page.
        /// </summary>
        public long? BeforeSequence { get; set; } = null;

        /// <summary>
        /// Messages returned when <see cref="MaxResults"/> is not set.
        /// </summary>
        public const int DefaultMaxResults = 30;

        /// <summary>
        /// Messages to return, 1 to 200. Default 30.
        /// </summary>
        public int MaxResults { get; set; } = DefaultMaxResults;

        /// <summary>
        /// Token of the last reply, to read older messages. Not with <see cref="BeforeSequence"/>.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationMessageEnumerateQuery()
        {
        }

        #endregion
    }
}
