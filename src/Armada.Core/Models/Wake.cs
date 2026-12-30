namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One activation of an employee for a standing order (AG-5.6). The row is unique for its order and due instant, so a
    /// takeover after a crash cannot launch the same wake twice, and an outcome is accepted only from the attempt that holds it.
    /// </summary>
    public class Wake
    {
        #region Public-Members

        /// <summary>
        /// Id (wak_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.WakeIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = Constants.DefaultTenantId;

        /// <summary>
        /// The order it wakes for. Empty for a one-time wake, which belongs to no order.
        /// </summary>
        public string StandingOrderId { get; set; } = String.Empty;

        /// <summary>
        /// The employee it wakes.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The due instant it stands for.
        /// </summary>
        public DateTime DueUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// What made it due.
        /// </summary>
        public WakeSourceEnum Source { get; set; } = WakeSourceEnum.Schedule;

        /// <summary>
        /// What fired it: the trigger, the person who woke it by hand, or the item that arrived. For a one-time wake, the
        /// person who asked for it, by hand or in the conversation, or the employee when it was its own idea.
        /// </summary>
        public string? SourceReference { get; set; } = null;

        /// <summary>
        /// Text that came with a wake asked for now: a person's note, or a trigger's digest. For a one-time wake, what to look
        /// at: the employee's note to itself, or what the person wants done.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// When a one-time wake was asked for. Null for every other wake.
        /// </summary>
        public DateTime? AskedUtc { get; set; } = null;

        /// <summary>
        /// The conversation a one-time wake was asked for in, where its turn runs and answers. Null when it was asked for
        /// elsewhere, and its turn runs in the employee's own thread.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The mission a one-time wake was asked for in, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Whether the note and the outcome text were left out, because the wake was asked for in another person's
        /// conversation. It is not stored.
        /// </summary>
        public bool IsPrivate { get; set; } = false;

        /// <summary>
        /// State.
        /// </summary>
        public WakeStateEnum State { get; set; } = WakeStateEnum.Claimed;

        /// <summary>
        /// Its outcome, once it has one.
        /// </summary>
        public WakeOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// What the employee said it did, or why the server recorded the outcome. While the wake waits: what holds it, or that it was
        /// moved to a later time.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// For Attention or Escalated: the condition it names.
        /// </summary>
        public string? Condition { get; set; } = null;

        /// <summary>
        /// The next wake the employee asked for, within the order's bounds.
        /// </summary>
        public DateTime? RequestedNextUtc { get; set; } = null;

        /// <summary>
        /// The attempt that holds the row, from 1. A takeover of a wake that had not started makes the next attempt.
        /// </summary>
        public int Attempt { get; set; } = 1;

        /// <summary>
        /// The scheduler instance that holds the attempt.
        /// </summary>
        public string? ClaimedBy { get; set; } = null;

        /// <summary>
        /// The inbox item its turn reads. The turn that holds the item is the attempt that may report.
        /// </summary>
        public string? InboxItemId { get; set; } = null;

        /// <summary>
        /// The turn that reported or ended it.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The voyage a Dispatch order sent.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// The lineage it opened.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The person its acts are checked against.
        /// </summary>
        public string? RequestedByUserId { get; set; } = null;

        /// <summary>
        /// Attribution: the employee's revision when it woke.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Attribution: the root of the employee's tree when it woke.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Attribution: the objective it works on, when its order names one.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Attribution: the duty it ran under, when one applies.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Attribution: what started the work. StandingOrder for a scheduled or manual wake, Event for a trigger.
        /// </summary>
        public WorkTriggerKindEnum TriggerKind { get; set; } = WorkTriggerKindEnum.StandingOrder;

        /// <summary>
        /// Attribution: the runtime login of the captain that ran it, when known.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The interval in minutes it was planned with. Null for a manual or triggered wake and for a cron order.
        /// </summary>
        public int? IntervalMinutes { get; set; } = null;

        /// <summary>
        /// Created, which is when it was claimed. For a one-time wake that waits, when it was asked for.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When its turn or dispatch was started.
        /// </summary>
        public DateTime? StartedUtc { get; set; } = null;

        /// <summary>
        /// When it ended.
        /// </summary>
        public DateTime? EndedUtc { get; set; } = null;

        /// <summary>
        /// Last change.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether it stands alone, without a standing order: a one-time wake, or one for the messages of a chat channel.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsOnce => Source == WakeSourceEnum.Once || IsListening;

        /// <summary>
        /// Whether it is for the messages of a channel the employee listens to. SourceReference is the link.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsListening => Source == WakeSourceEnum.Chat && String.IsNullOrEmpty(StandingOrderId);

        #endregion
    }
}
