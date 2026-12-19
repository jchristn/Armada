namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A question one employee asked another, answered in a read-only turn of the answerer (AG-7.4). The attribution names the answerer as the employee, and the lineage and the executive of the asker, which carry the cost.
    /// </summary>
    public class Consult : AttributedRecord
    {
        /// <summary>
        /// Consult ID (cns_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ConsultIdPrefix, 24);

        /// <summary>
        /// Tenant ID.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ConsultStateEnum State { get; set; } = ConsultStateEnum.Queued;

        /// <summary>
        /// The employee that asked.
        /// </summary>
        public string AskerEmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Name of the employee that asked. Read with the consult, not stored on it.
        /// </summary>
        public string? AskerName { get; set; } = null;

        /// <summary>
        /// Name of the employee that answers. Read with the consult, not stored on it.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The person the asking run works for.
        /// </summary>
        public string? AskerUserId { get; set; } = null;

        /// <summary>
        /// Conversation of the asking turn, when it has one. A late answer is told there.
        /// </summary>
        public string? AskerConversationId { get; set; } = null;

        /// <summary>
        /// The turn that asked.
        /// </summary>
        public string? AskerTurnId { get; set; } = null;

        /// <summary>
        /// The mission that asked.
        /// </summary>
        public string? AskerMissionId { get; set; } = null;

        /// <summary>
        /// The question.
        /// </summary>
        public string QuestionText { get; set; } = String.Empty;

        /// <summary>
        /// IDs and paths the question points to.
        /// </summary>
        [CollectionBound(ConsultService.MaxReferences, Reason = "ConsultService refuses more")]
        public List<string> References { get; set; } = new List<string>();

        /// <summary>
        /// The consult whose answerer asked this one.
        /// </summary>
        public string? ParentConsultId { get; set; } = null;

        /// <summary>
        /// How many consults it is nested in, counting itself.
        /// </summary>
        public int Depth { get; set; } = 1;

        /// <summary>
        /// Hops from the root of the lineage.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// The task that stands for it (tsk_ prefix).
        /// </summary>
        public string? TaskId { get; set; } = null;

        /// <summary>
        /// The answerer's turn.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The answer.
        /// </summary>
        public string? AnswerText { get; set; } = null;

        /// <summary>
        /// Why there is no answer.
        /// </summary>
        public string? ErrorText { get; set; } = null;

        /// <summary>
        /// The ticket in the asker's inbox that told it of a late answer.
        /// </summary>
        public string? InboxItemId { get; set; } = null;

        /// <summary>
        /// When the asker stopped waiting, so that the answer comes as a ticket.
        /// </summary>
        public DateTime? TicketedUtc { get; set; } = null;

        /// <summary>
        /// When it was asked.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the answerer started.
        /// </summary>
        public DateTime? StartedUtc { get; set; } = null;

        /// <summary>
        /// When it ended.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
