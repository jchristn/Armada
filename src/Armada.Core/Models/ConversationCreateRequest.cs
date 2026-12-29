namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/conversations.
    /// </summary>
    public class ConversationCreateRequest
    {
        #region Public-Members

        /// <summary>
        /// Optional title; defaults to "New conversation" and is replaced by the first message when left default.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Executive (emp_ prefix) whose office the conversation is in, or null
        /// for the built-in executive.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) of the caller to start the conversation in, at the top, or null for none. It must be for the
        /// same executive; without EmployeeId the conversation is with the executive of the folder.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// Vessel (vsl_ prefix) the conversation is about, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Objective (obj_ prefix) the conversation is focused on, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Playbooks for a conversation on a vessel, placed in each turn's prompt beside the vessel's context. Null leaves them
        /// as they are; an empty list clears them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook>? SelectedPlaybooks { get; set; } = null;

        /// <summary>
        /// True to let the owner and the members of the office read the conversation. Default false.
        /// </summary>
        public bool? Shared { get; set; } = null;

        /// <summary>
        /// Optional captain (cpt_ prefix) visible to the caller.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Optional Harbor (hbr_ prefix) visible to the caller that runs every turn of the conversation, so the
        /// captain works on that Harbor's machine. Null or empty runs turns where Armada picks (usually the Admiral
        /// host).
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Optional folder the captain runs in, on the machine that runs the turn (the Harbor's host, or the Admiral
        /// host when HarborId is not set). A leading ~ expands to that machine's home directory. Trimmed; maximum
        /// 1024 characters. Null or empty runs in a temporary scratch folder.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationCreateRequest()
        {
        }

        #endregion
    }
}
