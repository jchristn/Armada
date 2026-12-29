namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A conversation a person started in an executive's office. Only that person sees it, and the members of the office when
    /// it is shared. It keeps its own message history, captain, auto-approve setting, and the work started from it.
    /// </summary>
    public class Conversation
    {
        #region Public-Members

        /// <summary>
        /// Maximum length of <see cref="WorkingDirectory"/>.
        /// </summary>
        public const int MaxWorkingDirectoryLength = 1024;

        /// <summary>
        /// Unique identifier (ath_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant that owns the record.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The person who started the conversation.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Name of the person who started a shared conversation, or null when it is not shared (computed on read; not persisted).
        /// </summary>
        public string? UserName { get; set; } = null;

        /// <summary>
        /// Executive (emp_ prefix) whose office the conversation is in. Never null once the tenant has its
        /// built-in executive.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) the person who started the conversation keeps it in, or null. Only that person gets it.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// Order in the folder, lowest first; 0 outside folders. Only the person who started the conversation gets it.
        /// </summary>
        public int FolderPosition { get; set; } = 0;

        /// <summary>
        /// Vessel (vsl_ prefix) the conversation is about, or null. A conversation on a vessel runs its turns in a reading
        /// dock: a checkout of the vessel the turn can read and search, whose changes are never landed.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The reading dock (dck_ prefix) the conversation's turns read, while it has one; null before the first turn and
        /// after the dock was reclaimed (archived, deleted or idle past conversations.readingDockIdleMinutes).
        /// </summary>
        public string? DockId { get; set; } = null;

        /// <summary>
        /// Playbooks chosen for a conversation on a vessel, placed in each turn's prompt beside the vessel's context.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Objective (obj_ prefix) the conversation is focused on, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Whether the owner and the members of the office take part in the conversation. Default false: only the person who
        /// started it does. They read it and write in it; only that person changes it, deletes it or stops sharing it.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Conversation title. Never null; defaults to "New conversation" and is truncated to 200 characters.
        /// </summary>
        public string Title
        {
            get => _Title;
            set => _Title = String.IsNullOrWhiteSpace(value) ? "New conversation" : (value.Trim().Length > 200 ? value.Trim().Substring(0, 200) : value.Trim());
        }

        /// <summary>
        /// Captain (cpt_ prefix) that answers in this conversation, or null when no captain is selected.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// CLI tool permission policy override for this conversation's turns, or null to inherit (the captain's policy, then
        /// Permissions.TurnDefaultPolicy). Bypass requires an admin.
        /// </summary>
        public CliPermissionPolicyEnum? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// The CLI tool permission policy the conversation's next turn runs with, where it comes from, and any fallback
        /// (computed on read; not persisted).
        /// </summary>
        public CliPermissionResolution? CliPermission { get; set; } = null;

        /// <summary>
        /// Harbor (hbr_ prefix) that runs every turn of this conversation, or null to let Armada pick where turns
        /// run (usually the Admiral host). When set, turns run on that Harbor's machine and fail while it is not
        /// connected.
        /// </summary>
        public string? HarborId
        {
            get => _HarborId;
            set => _HarborId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Folder the captain runs in, on the machine that runs the turn (the pinned Harbor's host, or the Admiral
        /// host when <see cref="HarborId"/> is null), or null to run in a temporary scratch folder. A leading
        /// <c>~</c> expands to that machine's home directory. Trimmed; maximum 1024 characters.
        /// </summary>
        public string? WorkingDirectory
        {
            get => _WorkingDirectory;
            set
            {
                if (String.IsNullOrWhiteSpace(value))
                {
                    _WorkingDirectory = null;
                    return;
                }

                string trimmed = value.Trim();
                if (trimmed.Length > MaxWorkingDirectoryLength)
                    throw new ArgumentOutOfRangeException(nameof(WorkingDirectory), "WorkingDirectory must be at most " + MaxWorkingDirectoryLength + " characters.");
                _WorkingDirectory = trimmed;
            }
        }

        /// <summary>
        /// Latest conversation summary, used as context when older history is trimmed, or null.
        /// </summary>
        public string? SummaryText { get; set; } = null;

        /// <summary>
        /// UTC time of the latest summary, or null.
        /// </summary>
        public DateTime? SummaryUtc { get; set; } = null;

        /// <summary>
        /// Whether the conversation is pinned to the top of the list. Default false.
        /// </summary>
        public bool Pinned { get; set; } = false;

        /// <summary>
        /// Whether the conversation is archived (hidden from the list unless requested). Default false.
        /// </summary>
        public bool Archived { get; set; } = false;

        /// <summary>
        /// UTC time of the latest message, or null when the conversation has none.
        /// </summary>
        public DateTime? LastMessageUtc { get; set; } = null;

        /// <summary>
        /// Number of messages in the conversation. Minimum 0.
        /// </summary>
        public int MessageCount
        {
            get => _MessageCount;
            set => _MessageCount = value < 0 ? 0 : value;
        }

        /// <summary>
        /// Messages posted by the captain or Armada since the owner last marked the conversation read. Minimum 0.
        /// </summary>
        public int UnreadCount
        {
            get => _UnreadCount;
            set => _UnreadCount = value < 0 ? 0 : value;
        }

        /// <summary>
        /// Number of tracked work items still Active (computed on read; not persisted).
        /// </summary>
        public int ActiveWorkCount
        {
            get => _ActiveWorkCount;
            set => _ActiveWorkCount = value < 0 ? 0 : value;
        }

        /// <summary>
        /// Identifier of the captain turn currently running in this conversation, or null (computed on read; not persisted).
        /// </summary>
        public string? ActiveTurnId { get; set; } = null;

        /// <summary>
        /// UTC creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// UTC last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.ConversationIdPrefix, 24);
        private string _Title = "New conversation";
        private string? _HarborId = null;
        private string? _WorkingDirectory = null;
        private int _MessageCount = 0;
        private int _UnreadCount = 0;
        private int _ActiveWorkCount = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Conversation()
        {
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The conversation as other people may see it: without the folder its owner keeps it in.
        /// </summary>
        /// <returns>A copy.</returns>
        internal Conversation ForReaders()
        {
            Conversation copy = (Conversation)MemberwiseClone();
            copy.FolderId = null;
            copy.FolderPosition = 0;
            return copy;
        }

        #endregion
    }
}
