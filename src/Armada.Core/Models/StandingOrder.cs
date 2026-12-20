namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// A durable instruction an employee follows without being asked (AG-5.5), with its schedule and the state the wake
    /// scheduler keeps for it: the current interval, the next due instant, the last outcome and what holds it.
    /// </summary>
    public class StandingOrder
    {
        #region Public-Members

        /// <summary>
        /// Id (sor_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.StandingOrderIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = Constants.DefaultTenantId;

        /// <summary>
        /// The employee that follows it.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The employee's name when the order was read, or null.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// What it says.
        /// </summary>
        public StandingOrderDefinition Definition { get; set; } = new StandingOrderDefinition();

        /// <summary>
        /// State.
        /// </summary>
        public StandingOrderStateEnum State { get; set; } = StandingOrderStateEnum.Draft;

        /// <summary>
        /// Number of its latest revision; the first is 1.
        /// </summary>
        public int Revision { get; set; } = 1;

        /// <summary>
        /// Who made it.
        /// </summary>
        public StandingOrderOriginEnum Origin { get; set; } = StandingOrderOriginEnum.Person;

        /// <summary>
        /// The person on whose request it was made. What its wakes do is checked against this person's permissions. An order
        /// the employee made for itself names the executive's owner.
        /// </summary>
        public string? RequestedByUserId { get; set; } = null;

        /// <summary>
        /// The employee that made it, when an employee did.
        /// </summary>
        public string? CreatedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The conversation the employee set the order in for itself, where its wakes run, so that the person there (and the
        /// chat thread the conversation came from) gets each answer. Null runs them in the employee's own thread. Not shown
        /// in the API: only the person of that conversation may read it.
        /// </summary>
        [JsonIgnore]
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The interval in minutes the next wake is planned with. Starts at the minimum, doubles on Quiet and Failed, and
        /// returns to the minimum when something changes.
        /// </summary>
        public int CurrentIntervalMinutes { get; set; } = 15;

        /// <summary>
        /// When the next wake is due. Null while it is not Active.
        /// </summary>
        public DateTime? NextDueUtc { get; set; } = null;

        /// <summary>
        /// When it last woke.
        /// </summary>
        public DateTime? LastWakeUtc { get; set; } = null;

        /// <summary>
        /// Its last wake's outcome.
        /// </summary>
        public WakeOutcomeEnum? LastOutcome { get; set; } = null;

        /// <summary>
        /// The latest wake whose outcome was applied to the order, so an outcome is applied once even across a restart.
        /// </summary>
        public string? LastWakeId { get; set; } = null;

        /// <summary>
        /// Failed or Unreported outcomes in a row. Three pause it.
        /// </summary>
        public int ConsecutiveFailures { get; set; } = 0;

        /// <summary>
        /// The wake whose Attention or Escalated outcome holds it, until the item it raised is answered.
        /// </summary>
        public string? HeldByWakeId { get; set; } = null;

        /// <summary>
        /// The condition that holds it, in the employee's words.
        /// </summary>
        public string? HeldCondition { get; set; } = null;

        /// <summary>
        /// The item raised for the condition, which is updated in place and withdrawn when the condition clears.
        /// </summary>
        public string? HeldItemId { get; set; } = null;

        /// <summary>
        /// Why it was paused, when it was.
        /// </summary>
        public string? PausedReason { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last change.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether an Attention or Escalated outcome holds it.
        /// </summary>
        public bool IsHeld => !String.IsNullOrEmpty(HeldByWakeId);

        #endregion
    }
}
