namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The questions an employee asked with one ask_user call. A conversation has one open set at most, and a person answers all
    /// of it at once.
    /// </summary>
    public class ConversationQuestionSet
    {
        /// <summary>
        /// Most questions of a set.
        /// </summary>
        public const int MaxQuestions = 4;

        /// <summary>
        /// Set id (cqs_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ConversationQuestionSetIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The person the conversation belongs to.
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// Conversation (ath_ prefix).
        /// </summary>
        public string ConversationId { get; set; } = String.Empty;

        /// <summary>
        /// The Question message that shows it (amg_ prefix).
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// The turn that asked, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The employee that asked, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ConversationQuestionStateEnum State { get; set; } = ConversationQuestionStateEnum.Open;

        /// <summary>
        /// The questions, numbered from 1 in this order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most four questions")]
        public List<ConversationQuestion> Questions { get; set; } = new List<ConversationQuestion>();

        /// <summary>
        /// The answers in the order of the questions. Empty unless it was answered.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One answer for each question")]
        public List<ConversationQuestionAnswer> Answers { get; set; } = new List<ConversationQuestionAnswer>();

        /// <summary>
        /// The person's message that closed it (amg_ prefix): the answer as text, or the message written instead. Null while it is
        /// open and when it was dismissed.
        /// </summary>
        public string? AnswerMessageId { get; set; } = null;

        /// <summary>
        /// The person who closed it, or null while it is open.
        /// </summary>
        public string? ClosedByUserId { get; set; } = null;

        /// <summary>
        /// When it was asked (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it closed (UTC), or null while it is open.
        /// </summary>
        public DateTime? ClosedUtc { get; set; } = null;
    }
}
