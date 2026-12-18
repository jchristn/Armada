namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Which members of one pipeline stage a caller actually sent in an update. Deserialize the same request body into
    /// this type next to the typed <see cref="PipelineStage"/>: the JSON reader calls a property's setter only when the
    /// member is present (including an explicit null), so each <c>...Sent</c> flag tells an omitted member from a sent
    /// one. Used by <see cref="Armada.Core.Services.PipelineStageMerge"/> to keep stored values for omitted members.
    /// </summary>
    public sealed class PipelineStageFieldPresence
    {
        #region Public-Members

        /// <summary>Stage id, when sent.</summary>
        public string? Id { get => _Id; set { _Id = value; IdSent = true; } }

        /// <summary>Stage order, when sent.</summary>
        public int? Order { get => _Order; set { _Order = value; OrderSent = true; } }

        /// <summary>Employee id, when sent.</summary>
        public string? EmployeeId { get => _EmployeeId; set { _EmployeeId = value; EmployeeIdSent = true; } }

        /// <summary>Duty, when sent (an explicit null clears the stored duty).</summary>
        public DutyEnum? Duty { get => _Duty; set { _Duty = value; DutySent = true; } }

        /// <summary>Stage description, when sent.</summary>
        public string? Description { get => _Description; set { _Description = value; DescriptionSent = true; } }

        /// <summary>Optional flag, when sent.</summary>
        public bool? IsOptional { get => _IsOptional; set { _IsOptional = value; IsOptionalSent = true; } }

        /// <summary>Review flag, when sent.</summary>
        public bool? RequiresReview { get => _RequiresReview; set { _RequiresReview = value; RequiresReviewSent = true; } }

        /// <summary>Review deny action, when sent.</summary>
        public ReviewDenyActionEnum? ReviewDenyAction { get => _ReviewDenyAction; set { _ReviewDenyAction = value; ReviewDenyActionSent = true; } }

        /// <summary>
        /// First-response timeout in milliseconds as sent, or null.
        /// </summary>
        public int? FirstResponseTimeoutMs { get => _FirstResponseTimeoutMs; set { _FirstResponseTimeoutMs = value; FirstResponseTimeoutMsSent = true; } }

        /// <summary>
        /// Stage budget in minutes as sent, or null.
        /// </summary>
        public int? StageBudgetMinutes { get => _StageBudgetMinutes; set { _StageBudgetMinutes = value; StageBudgetMinutesSent = true; } }

        /// <summary>
        /// Overrun action as sent, or null.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get => _OverrunAction; set { _OverrunAction = value; OverrunActionSent = true; } }

        /// <summary>Captain target, when sent (an explicit null clears the stored target).</summary>
        public CaptainTarget? CaptainTarget { get => _CaptainTarget; set { _CaptainTarget = value; CaptainTargetSent = true; } }

        /// <summary>Whether <see cref="Id"/> was sent.</summary>
        [JsonIgnore]
        public bool IdSent { get; set; } = false;

        /// <summary>Whether <see cref="Order"/> was sent.</summary>
        [JsonIgnore]
        public bool OrderSent { get; set; } = false;

        /// <summary>Whether <see cref="EmployeeId"/> was sent.</summary>
        [JsonIgnore]
        public bool EmployeeIdSent { get; set; } = false;

        /// <summary>Whether <see cref="Duty"/> was sent.</summary>
        [JsonIgnore]
        public bool DutySent { get; set; } = false;

        /// <summary>Whether <see cref="Description"/> was sent.</summary>
        [JsonIgnore]
        public bool DescriptionSent { get; set; } = false;

        /// <summary>Whether <see cref="IsOptional"/> was sent.</summary>
        [JsonIgnore]
        public bool IsOptionalSent { get; set; } = false;

        /// <summary>Whether <see cref="RequiresReview"/> was sent.</summary>
        [JsonIgnore]
        public bool RequiresReviewSent { get; set; } = false;

        /// <summary>Whether <see cref="ReviewDenyAction"/> was sent.</summary>
        [JsonIgnore]
        public bool ReviewDenyActionSent { get; set; } = false;

        /// <summary>
        /// Whether FirstResponseTimeoutMs was present in the request body.
        /// </summary>
        [JsonIgnore]
        public bool FirstResponseTimeoutMsSent { get; set; } = false;

        /// <summary>
        /// Whether StageBudgetMinutes was present in the request body.
        /// </summary>
        [JsonIgnore]
        public bool StageBudgetMinutesSent { get; set; } = false;

        /// <summary>
        /// Whether OverrunAction was present in the request body.
        /// </summary>
        [JsonIgnore]
        public bool OverrunActionSent { get; set; } = false;

        /// <summary>Whether <see cref="CaptainTarget"/> was sent.</summary>
        [JsonIgnore]
        public bool CaptainTargetSent { get; set; } = false;

        #endregion

        #region Private-Members

        private string? _Id = null;
        private int? _Order = null;
        private string? _EmployeeId = null;
        private DutyEnum? _Duty = null;
        private string? _Description = null;
        private bool? _IsOptional = null;
        private bool? _RequiresReview = null;
        private ReviewDenyActionEnum? _ReviewDenyAction = null;
        private CaptainTarget? _CaptainTarget = null;
        private int? _FirstResponseTimeoutMs = null;
        private int? _StageBudgetMinutes = null;
        private StageOverrunActionEnum? _OverrunAction = null;

        #endregion
    }
}
