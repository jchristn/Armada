namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Body of POST /api/v1/conversations/enumerate.
    /// </summary>
    public class ConversationEnumerateRequest : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Case-insensitive substring matched against the title, or null.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Whether archived conversations are included. Default false.
        /// </summary>
        public bool IncludeArchived { get; set; } = false;

        /// <summary>
        /// True for the conversations other people shared in the offices the caller owns or is a member of, instead of the
        /// caller's own. Default false.
        /// </summary>
        public bool SharedWithMe { get; set; } = false;

        /// <summary>
        /// Executive (emp_ prefix) whose conversations to return, or null for every one.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Vessel (vsl_ prefix) the conversations are about, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Objective (obj_ prefix) the conversations are focused on, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) whose conversations to return, in the order of the folder, or null. Conversations in its
        /// subfolders are not included.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// True for only the conversations outside folders. Default false, which returns all of them whether in a folder or not.
        /// </summary>
        public bool Unfiled { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationEnumerateRequest() : base(25, 100)
        {
        }
        #endregion
    }
}
