namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating conversations.
    /// </summary>
    public class ConversationEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Server-side search text, or null.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Include archived conversations. Default false.
        /// </summary>
        public bool IncludeArchived { get; set; } = false;

        /// <summary>
        /// Executive whose conversations to return, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Vessel the conversations are about, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Objective the conversations are focused on, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Only the conversations directly in this folder, in its order, or null.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// Only the conversations outside folders.
        /// </summary>
        public bool Unfiled { get; set; } = false;

        /// <summary>
        /// True for the conversations shared in the offices the caller owns or is a member of, instead of the caller's own.
        /// </summary>
        public bool SharedWithMe { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationEnumerateQuery() : base(50)
        {
        }

        #endregion
    }
}
