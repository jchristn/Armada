namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Payload of <c>mission.stage_over_budget</c>, <c>mission.stage_rerouted</c> and
    /// <c>mission.stage_escalated_for_time</c> (R17-4.6): the resolved settings with their sources, what happened, and why.
    /// </summary>
    public sealed class StageTimeEventPayload
    {
        #region Public-Members

        /// <summary>What made the stage overrun.</summary>
        public StageOverrunTriggerEnum Trigger { get; set; } = StageOverrunTriggerEnum.Budget;

        /// <summary>What Armada did: Reroute, Escalate, HoldForPerson, Fail, or NoAction (WarnOnly).</summary>
        public WorkRecoveryActionEnum Action { get; set; } = WorkRecoveryActionEnum.NoAction;

        /// <summary>Why, for example "no first response in 300 s, 2 times".</summary>
        public string Reason { get; set; } = "";

        /// <summary>Effective first-response timeout in milliseconds, or null.</summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>Where the first-response timeout came from.</summary>
        public StageTimeSourceEnum FirstResponseTimeoutSource { get; set; } = StageTimeSourceEnum.None;

        /// <summary>Effective stage budget in minutes, or null.</summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>Where the stage budget came from.</summary>
        public StageTimeSourceEnum StageBudgetSource { get; set; } = StageTimeSourceEnum.None;

        /// <summary>Effective overrun action.</summary>
        public StageOverrunActionEnum OverrunAction { get; set; } = StageOverrunActionEnum.RerouteThenEscalate;

        /// <summary>Where the overrun action came from.</summary>
        public StageTimeSourceEnum OverrunActionSource { get; set; } = StageTimeSourceEnum.Server;

        /// <summary>The stage's run time so far, in whole minutes.</summary>
        public int ElapsedMinutes { get; set; } = 0;

        /// <summary>First-response timeouts on the slow captain.</summary>
        public int FirstResponseTimeouts { get; set; } = 0;

        /// <summary>The captain the stage ran on.</summary>
        public string? FromCaptainId { get; set; } = null;

        /// <summary>That captain's name.</summary>
        public string? FromCaptainName { get; set; } = null;

        /// <summary>The captain it moved to, when known (an escalation names it; a reroute is decided by routing).</summary>
        public string? ToCaptainName { get; set; } = null;

        #endregion
    }
}
