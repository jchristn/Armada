namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A durable agent: a definition (instructions, duties, routing and time limits), a place in the organization tree and
    /// a status. The definition is versioned, and every change to it writes an <see cref="EmployeeRevision"/>.
    /// </summary>
    public class Employee
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (emp_ prefix).
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when the value is null or empty.</exception>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier. Required when the employee is stored.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Short name, unique in the tenant and kept through a rename (AG-3.10): lowercase letters, digits and hyphens. The
        /// Agent Card's address, the CLI and any tool named for the employee use it. Given from the name when it is stored
        /// without one.
        /// </summary>
        public string? Handle { get; set; } = null;

        /// <summary>
        /// User the employee belongs to. When <see cref="Scope"/> is UserSpecific, only this user and admins see it.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Ownership scope: a tenant-wide employee is visible to everyone in the tenant and editable by admins; a
        /// user-specific one belongs to <see cref="UserId"/>.
        /// </summary>
        public ScopeEnum Scope { get; set; } = ScopeEnum.TenantWide;

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when the value is null or empty.</exception>
        public string Name
        {
            get => _Name;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Name));
                _Name = value;
            }
        }

        /// <summary>
        /// Job title for display, for example "VP of Product".
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the employee does.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// What happens when a run of this employee wants to use a tool that needs permission, or null to inherit: the
        /// captain's policy, then the server default. Set through PUT /api/v1/employees/{id}/cli-permission-policy; saving the
        /// employee keeps it.
        /// </summary>
        public CliPermissionPolicyEnum? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// Manager. Null for the root of a tree.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// The person a root employee answers to. Null for an employee with a manager and for a built-in root.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// The employee that created this one, when one did. Not always its manager.
        /// </summary>
        public string? CreatedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who created this employee, when one did.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Whether the employee takes work.
        /// </summary>
        public EmployeeStatusEnum Status { get; set; } = EmployeeStatusEnum.Active;

        /// <summary>
        /// Whether every organization of the tenant may give the employee work.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Whether the employee is an executive, with an office where people talk to it.
        /// </summary>
        public bool HasOffice { get; set; } = false;

        /// <summary>
        /// Whether Armada created the employee. A built-in employee is not renamed or retired.
        /// </summary>
        public bool IsBuiltIn { get; set; } = false;

        /// <summary>
        /// Where the employee's work is done.
        /// </summary>
        public EmployeeRuntimeKindEnum RuntimeKind { get; set; } = EmployeeRuntimeKindEnum.Local;

        /// <summary>
        /// Who outside its organization may reach the employee.
        /// </summary>
        public EmployeeExposureEnum Exposure { get; set; } = EmployeeExposureEnum.None;

        /// <summary>
        /// The active revision of the definition (erv_ prefix).
        /// </summary>
        public string? CurrentRevisionId { get; set; } = null;

        /// <summary>
        /// Name of the prompt template that holds the employee's instructions.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when the value is null or empty.</exception>
        public string PromptTemplateName
        {
            get => _PromptTemplateName;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(PromptTemplateName));
                _PromptTemplateName = value;
            }
        }

        /// <summary>
        /// Duties the employee is qualified for, each at most once.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties
        {
            get => _Duties;
            set => _Duties = value ?? new List<DutyEnum>();
        }

        /// <summary>
        /// Preferred captain. Applies only when <see cref="CaptainPriorities"/> is empty.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Ordered captain classes for assignment. Empty means the default captain.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> CaptainPriorities
        {
            get => _CaptainPriorities;
            set => _CaptainPriorities = value ?? new List<EmployeeCaptainPriority>();
        }

        /// <summary>
        /// Ordered ladder of captain classes, lowest rung first, that a failed stage of this employee tiers up on. Empty
        /// means a tier-up picks a captain with a strictly higher effective tier.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> Ladder
        {
            get => _Ladder;
            set => _Ladder = value ?? new List<EmployeeCaptainPriority>();
        }

        /// <summary>
        /// Selection strategy for the employee's missions. Null keeps the server-wide strategy.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// What to do when a captain class is unavailable.
        /// </summary>
        public EmployeePriorityAvailabilityEnum PriorityAvailability { get; set; } = EmployeePriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// What to do when every captain class is exhausted. Ignored by WaitForFirstPriority.
        /// </summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion { get; set; } = EmployeePriorityExhaustionEnum.Wait;

        /// <summary>
        /// First-response timeout for the employee's stages, in milliseconds (1,000 to 1,800,000). Null inherits the next
        /// level.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? FirstResponseTimeoutMs
        {
            get => _FirstResponseTimeoutMs;
            set => _FirstResponseTimeoutMs = StageTimeLimits.CheckFirstResponseTimeoutMs(value, nameof(FirstResponseTimeoutMs));
        }

        /// <summary>
        /// Wall-clock budget for the employee's stages, in minutes (1 to 1,440). Null inherits the next level.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? StageBudgetMinutes
        {
            get => _StageBudgetMinutes;
            set => _StageBudgetMinutes = StageTimeLimits.CheckStageBudgetMinutes(value, nameof(StageBudgetMinutes));
        }

        /// <summary>
        /// What to do when a stage of this employee exceeds its budget. Null inherits the next level.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;

        /// <summary>
        /// What an executive sets for its own turns. Null, or a null field in it, follows the server's settings.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>
        /// A JSON Schema the input of its work must match, or null (AG-6.13).
        /// </summary>
        public string? InputSchema { get; set; } = null;

        /// <summary>
        /// A JSON Schema its submitted result must match, or null. A result that fails it gets one repair attempt (AG-6.13).
        /// </summary>
        public string? ResultSchema { get; set; } = null;

        /// <summary>
        /// Checks of its results that need no repository (AG-6.13).
        /// </summary>
        [CollectionBound(StageOutputCheck.MaxPerEmployee, Reason = "EmployeeResultContract refuses more")]
        public List<StageOutputCheck> OutputChecks { get; set; } = new List<StageOutputCheck>();

        /// <summary>
        /// Counts the writes to the stored record. A write that was prepared from an older number is not made.
        /// </summary>
        [JsonIgnore]
        public long ChangeNumber { get; set; } = 0;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.EmployeeIdPrefix, 24);
        private string _Name = "Employee";
        private string _PromptTemplateName = "employee.worker";
        private List<DutyEnum> _Duties = new List<DutyEnum>();
        private List<EmployeeCaptainPriority> _CaptainPriorities = new List<EmployeeCaptainPriority>();
        private List<EmployeeCaptainPriority> _Ladder = new List<EmployeeCaptainPriority>();
        private int? _FirstResponseTimeoutMs = null;
        private int? _StageBudgetMinutes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Employee()
        {
        }

        /// <summary>
        /// Instantiate with a name and a prompt template.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <param name="promptTemplateName">Prompt template name.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public Employee(string name, string promptTemplateName)
        {
            Name = name;
            PromptTemplateName = promptTemplateName;
        }

        #endregion
    }
}
