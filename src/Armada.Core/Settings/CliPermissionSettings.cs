namespace Armada.Core.Settings
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Settings for CLI tool permissions: how a CLI captain's own tools (shell, web fetch, file tools outside accepted
    /// edits) are permitted when no conversation, employee, or captain policy applies, who may approve a permission
    /// prompt, and how long a prompt waits. All values apply live (to the next launch; a pending prompt keeps its
    /// expiry).
    /// </summary>
    public class CliPermissionSettings
    {
        #region Public-Members

        /// <summary>
        /// Server default for turns of a conversation and for milestone narrations. Default ApproveInArmada: the CLI's
        /// permission prompts become CLI permission requests that an approver decides in Armada (runtimes without a prompt
        /// hook run as Refuse). A captain whose own policy is Bypass bypasses in a turn only when this is Bypass too, because
        /// any user of the tenant can start one.
        /// </summary>
        public CliPermissionPolicyEnum TurnDefaultPolicy { get; set; } = CliPermissionPolicyEnum.ApproveInArmada;

        /// <summary>
        /// Server default for missions whose employee and captain have no CliPermissionPolicy. Default Bypass: missions run
        /// unattended and a prompting default would hold every mission on approvals.
        /// </summary>
        public CliPermissionPolicyEnum MissionDefaultPolicy { get; set; } = CliPermissionPolicyEnum.Bypass;

        /// <summary>
        /// When true, the owner of a conversation or of a mission a person dispatched directly may decide its permission
        /// prompts (allow once or deny). When false (the default), only global admins and the tenant's tenant admins may.
        /// Inside the organization of an executive the approvers of that executive decide, whatever this says. Remembering a
        /// decision as a rule always requires an admin.
        /// </summary>
        public bool AllowOwnerApproval { get; set; } = false;

        /// <summary>
        /// Seconds the process waits for the answer to a permission prompt. Then the run is stopped with its work kept, the
        /// request stays open in Needs You, and the answer resumes the work. Default 600 (10 minutes), minimum 10, maximum
        /// 3600; out-of-range values are clamped.
        /// </summary>
        public int PromptParkSeconds
        {
            get => _PromptParkSeconds;
            set => _PromptParkSeconds = value < 10 ? 10 : (value > 3600 ? 3600 : value);
        }

        #endregion

        #region Private-Members

        private int _PromptParkSeconds = 600;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public CliPermissionSettings()
        {
        }

        #endregion
    }
}
