namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The situation a recovery decision is looked up by (R17-2.2): the mission's status and landing mode, the cause,
    /// whether that cause's allowance is left, the kind of stage, whether a freeze holds it, and where it works.
    /// </summary>
    public sealed class RecoveryTableKey
    {
        #region Public-Members

        /// <summary>The mission's status.</summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.InProgress;

        /// <summary>The landing mode that applies to the mission (voyage, then vessel, then global).</summary>
        public LandingModeEnum LandingMode { get; set; } = LandingModeEnum.MergeAndPush;

        /// <summary>Why the stage stopped or its landing was lost.</summary>
        public RecoveryCauseEnum Cause { get; set; } = RecoveryCauseEnum.ProcessExit;

        /// <summary>Whether the cause's allowance is left.</summary>
        public RecoveryBudgetStateEnum Budget { get; set; } = RecoveryBudgetStateEnum.Within;

        /// <summary>The kind of stage.</summary>
        public RecoveryDutyKindEnum DutyKind { get; set; } = RecoveryDutyKindEnum.Work;

        /// <summary>Whether a freeze holds the stage from starting again.</summary>
        public RecoveryAdmissionStateEnum Admission { get; set; } = RecoveryAdmissionStateEnum.Open;

        /// <summary>Where the stage works (AG-6.7). Only a dock has a branch to preserve and something to land.</summary>
        public WorkspaceKindEnum Workspace { get; set; } = WorkspaceKindEnum.Dock;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Describe the key for logs and test failures.
        /// </summary>
        /// <returns>The description.</returns>
        public override string ToString()
        {
            return Status + "/" + LandingMode + "/" + Cause + "/" + Budget + "/" + DutyKind + "/" + Admission + "/" + Workspace;
        }

        #endregion
    }
}
