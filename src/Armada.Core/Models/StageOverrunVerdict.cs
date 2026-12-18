namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What the recovery owner decided for an overrunning stage (R17-4.5).
    /// </summary>
    public sealed class StageOverrunVerdict
    {
        #region Public-Members

        /// <summary>
        /// The action: Reroute, Tier up, HoldForPerson, Fail, or NoAction (WarnOnly: record and notify, keep running).
        /// </summary>
        public WorkRecoveryActionEnum Action { get; set; } = WorkRecoveryActionEnum.NoAction;

        /// <summary>What made the stage overrun.</summary>
        public StageOverrunTriggerEnum Trigger { get; set; } = StageOverrunTriggerEnum.Budget;

        /// <summary>The stage's effective time settings and their sources.</summary>
        public StageTimeSettings Settings { get; set; } = new StageTimeSettings();

        /// <summary>Whole minutes the stage had run when it was decided.</summary>
        public int ElapsedMinutes { get; set; } = 0;

        /// <summary>Why, in one sentence, for example "no first response in 300 s, 2 times".</summary>
        public string Reason { get; set; } = "";

        #endregion
    }
}
