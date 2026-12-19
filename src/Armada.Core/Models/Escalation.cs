namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// "I cannot settle this" (AG-7.7): a question an employee raises to its manager, and from there upward until someone answers.
    /// </summary>
    public class Escalation : AttributedRecord
    {
        /// <summary>
        /// Escalation id (esc_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.EscalationIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public EscalationStateEnum State { get; set; } = EscalationStateEnum.Open;

        /// <summary>
        /// The question.
        /// </summary>
        public string Question { get; set; } = String.Empty;

        /// <summary>
        /// What the answer needs to know, or null.
        /// </summary>
        public string? Context { get; set; } = null;

        /// <summary>
        /// The choices offered, none when the question is open.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most six options")]
        public List<EscalationOption> Options { get; set; } = new List<EscalationOption>();

        /// <summary>
        /// The option its raiser recommends, counted from 1, or null.
        /// </summary>
        public int? Recommendation { get; set; } = null;

        /// <summary>
        /// How much it matters.
        /// </summary>
        public EscalationSeverityEnum Severity { get; set; } = EscalationSeverityEnum.Normal;

        /// <summary>
        /// Whether the work that raised it waits for the answer.
        /// </summary>
        public bool Blocking { get; set; } = false;

        /// <summary>
        /// The language the question and options are written in (a shipped locale).
        /// </summary>
        public string? Language { get; set; } = null;

        /// <summary>
        /// Who it waits for, or who answered it.
        /// </summary>
        public EscalationLevelEnum Level { get; set; } = EscalationLevelEnum.Person;

        /// <summary>
        /// The employee it waits for, or null when it waits for a person.
        /// </summary>
        public string? HolderEmployeeId { get; set; } = null;

        /// <summary>
        /// When it reached the one it waits for (UTC).
        /// </summary>
        public DateTime HeldSinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The mission that raised it, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The voyage of that mission, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// The conversation of the turn that raised it, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The turn that raised it, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The person the work that raised it runs for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// What makes it the same question: its words without case and spacing, hashed.
        /// </summary>
        public string QuestionKey { get; set; } = String.Empty;

        /// <summary>
        /// The option chosen, counted from 1, or null.
        /// </summary>
        public int? AnswerOption { get; set; } = null;

        /// <summary>
        /// The answer in words, or null.
        /// </summary>
        public string? AnswerText { get; set; } = null;

        /// <summary>
        /// The employee that answered, or null.
        /// </summary>
        public string? AnsweredByEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who answered, or null.
        /// </summary>
        public string? AnsweredByUserId { get; set; } = null;

        /// <summary>
        /// When it was answered or cancelled (UTC), or null.
        /// </summary>
        public DateTime? AnsweredUtc { get; set; } = null;

        /// <summary>
        /// When it was raised (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
