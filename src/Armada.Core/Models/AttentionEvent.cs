namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One act of a person, written when it happens: what it answered, how long that had waited, how long it was open on a
    /// screen and from which client it came. The attention measure is computed from these rows.
    /// </summary>
    public class AttentionEvent
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (ate_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant of the person.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person that acted (usr_).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Whether the act answered a waiting item or stepped into open work.
        /// </summary>
        public AttentionClassEnum Class { get; set; } = AttentionClassEnum.Answer;

        /// <summary>
        /// What the person did.
        /// </summary>
        public AttentionActEnum Act { get; set; } = AttentionActEnum.Approved;

        /// <summary>
        /// What it was about.
        /// </summary>
        public AttentionItemKindEnum ItemKind { get; set; } = AttentionItemKindEnum.Mission;

        /// <summary>
        /// Identifier of that item.
        /// </summary>
        public string ItemId { get; set; } = String.Empty;

        /// <summary>
        /// Mission the item is about (msn_), or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Employee whose work or request it was (emp_), or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Root of that employee's tree at the time (emp_), or null.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Lineage of the work (lin_), or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Objective of the work (obj_), or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Milliseconds from the moment the item asked for a person until this act. Null when the item did not wait for one.
        /// </summary>
        public long? WaitedMs { get; set; } = null;

        /// <summary>
        /// Milliseconds the item was open on the person's screen, when the client sent it.
        /// </summary>
        public long? OpenMs { get; set; } = null;

        /// <summary>
        /// Whether the person followed a link from the card before acting, when the client sent it.
        /// </summary>
        public bool? FollowedLink { get; set; } = null;

        /// <summary>
        /// Client the act came from.
        /// </summary>
        public AttentionClientEnum Client { get; set; } = AttentionClientEnum.Unknown;

        /// <summary>
        /// Kind of the credential the act was done with, or null when it is not known.
        /// </summary>
        public CredentialKindEnum? CredentialKind { get; set; } = null;

        /// <summary>
        /// Credential the act was done with (crd_), or null for a session.
        /// </summary>
        public string? CredentialId { get; set; } = null;

        /// <summary>
        /// Whether the act took the person's attention. False when a harness token answered for its owner.
        /// </summary>
        public bool CountsAsAttention { get; set; } = true;

        /// <summary>
        /// When the person acted (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.AttentionEventIdPrefix, 24);

        #endregion
    }
}
