namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Body of POST /api/v1/conversations/{id}/messages/enumerate.
    /// </summary>
    public class ConversationMessageEnumerateRequest
    {
        #region Public-Members

        /// <summary>
        /// Messages in a page when the caller names no number.
        /// </summary>
        public const int DefaultPageSize = 50;

        /// <summary>
        /// Most messages in a page.
        /// </summary>
        public const int MaxPageSize = 200;

        /// <summary>
        /// Return messages with a sequence lower than this (paging backwards), or null for the newest page.
        /// </summary>
        public int? BeforeSequence { get; set; } = null;

        /// <summary>
        /// Most messages to return, or null for 50. Minimum 1, maximum 200.
        /// </summary>
        public int? MaxResults
        {
            get => _MaxResults;
            set => _MaxResults = value.HasValue ? Math.Clamp(value.Value, 1, MaxPageSize) : null;
        }

        /// <summary>
        /// The ContinuationToken of the previous page, to read the messages before it, or null for the newest page. Not combined
        /// with BeforeSequence.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        #endregion

        #region Private-Members

        private int? _MaxResults = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationMessageEnumerateRequest()
        {
        }

        #endregion
    }
}
