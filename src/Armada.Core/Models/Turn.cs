namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One reasoning run of an employee that is not a mission: an answer to a message, a follow-up, a report.
    /// </summary>
    public class Turn
    {
        #region Public-Members

        /// <summary>Unique identifier (trn_ prefix).</summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.TurnIdPrefix, 24);

        /// <summary>Tenant of the turn.</summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>Person the turn works for.</summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>Employee the turn runs as, or null when none could be resolved.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Revision of the employee the turn runs with.</summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>Why the turn runs.</summary>
        public TurnKindEnum Kind { get; set; } = TurnKindEnum.Message;

        /// <summary>State. Changed only through <see cref="Armada.Core.Services.TurnService"/>.</summary>
        public TurnStateEnum State { get; set; } = TurnStateEnum.Queued;

        /// <summary>Conversation (ath_) the turn belongs to, or null.</summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>Inbox item the turn answers, or null.</summary>
        public string? InboxItemId { get; set; } = null;

        /// <summary>Message reserved for the reply, or null before it is reserved.</summary>
        public string? ReplyMessageId { get; set; } = null;

        /// <summary>Lineage the turn belongs to, or null.</summary>
        public string? LineageId { get; set; } = null;

        /// <summary>Number of hand-ons between the root of the lineage and this turn.</summary>
        public int Hop { get; set; } = 0;

        /// <summary>Depth of the turn below the root of the lineage.</summary>
        public int Depth { get; set; } = 0;

        /// <summary>Run token (rtk_) of the turn, or null before one is minted.</summary>
        public string? RunTokenId { get; set; } = null;

        /// <summary>Captain the turn runs on.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>Why a queued turn has not started, or null.</summary>
        public MissionAssignmentBlockerReasonEnum? WaitReason { get; set; } = null;

        /// <summary>The wait in one sentence, or null.</summary>
        public string? WaitDetail { get; set; } = null;

        /// <summary>Why the turn failed, was cancelled or was interrupted, or null.</summary>
        public string? EndReason { get; set; } = null;

        /// <summary>
        /// For an interrupted turn: the later turn (trn_) that was told what this one had done, or null while nobody was.
        /// </summary>
        public string? ToldByTurnId { get; set; } = null;

        /// <summary>When the turn was stored (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the dispatcher admitted the turn (UTC), or null.</summary>
        public DateTime? StartedUtc { get; set; } = null;

        /// <summary>When the turn ended (UTC), or null.</summary>
        public DateTime? EndedUtc { get; set; } = null;

        /// <summary>When the row last changed (UTC).</summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Turn()
        {
        }

        #endregion
    }
}
