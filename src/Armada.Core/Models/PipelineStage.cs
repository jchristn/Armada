namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// A single stage within a pipeline, associating an employee with an execution order.
    /// </summary>
    public class PipelineStage
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier.
        /// </summary>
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
        /// Pipeline identifier this stage belongs to.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// Execution order within the pipeline (1-based).
        /// </summary>
        public int Order
        {
            get => _Order;
            set => _Order = value < 1 ? 1 : value;
        }

        /// <summary>
        /// Name of the employee for this stage (references Employee.Name).
        /// </summary>
        public string EmployeeName
        {
            get => _EmployeeName;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(EmployeeName));
                _EmployeeName = value;
            }
        }

        /// <summary>
        /// Identifier of that employee (emp_), or null when the name matches none.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for the duty the employee name stands for.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Reserved. Marks a stage as optional (the original design let the Admiral skip such a stage), but no skip
        /// policy was ever defined: the value is stored, returned, and shown in the dashboard and TUI, and dispatch
        /// currently runs every stage regardless. Kept for API compatibility.
        /// </summary>
        public bool IsOptional { get; set; } = false;

        /// <summary>
        /// Description of what this stage does (e.g. "Plan the voyage", "Review the diff").
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Whether this stage requires an explicit review approval before the pipeline may continue.
        /// </summary>
        public bool RequiresReview { get; set; } = false;

        /// <summary>
        /// Action to take when the review gate is denied.
        /// </summary>
        public ReviewDenyActionEnum ReviewDenyAction { get; set; } = ReviewDenyActionEnum.RetryStage;

        /// <summary>
        /// Optional captain target for this stage's missions, for example "lowest usage Codex" for a Judge stage. Null
        /// routes the stage by its employee. A mission target and the voyage assignment for the stage's employee win over
        /// it; it wins over the employee's priorities and default captain. Copied onto each mission when the voyage is
        /// created, so a later pipeline edit does not change running voyages.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// First-response timeout for stages run by this pipeline stage, in milliseconds (R17-4.1); null inherits the next level.
        /// Range 1,000 to 1,800,000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? FirstResponseTimeoutMs
        {
            get => _FirstResponseTimeoutMs;
            set => _FirstResponseTimeoutMs = StageTimeLimits.CheckFirstResponseTimeoutMs(value, nameof(FirstResponseTimeoutMs));
        }

        /// <summary>
        /// Wall-clock budget for stages run by this pipeline stage, in minutes, counted across relaunches and excluding time spent Pending
        /// (R17-4.1); null inherits the next level. Range 1 to 1,440.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? StageBudgetMinutes
        {
            get => _StageBudgetMinutes;
            set => _StageBudgetMinutes = StageTimeLimits.CheckStageBudgetMinutes(value, nameof(StageBudgetMinutes));
        }

        /// <summary>
        /// What to do when a stage run by this pipeline stage exceeds its budget (R17-4.1); null inherits the next level.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;

        #endregion

        #region Private-Members

        private int? _FirstResponseTimeoutMs = null;
        private int? _StageBudgetMinutes = null;

        private string _Id = Constants.IdGenerator.GenerateKSortable("pps_", 24);
        private int _Order = 1;
        private string _EmployeeName = "Worker";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public PipelineStage()
        {
        }

        /// <summary>
        /// Instantiate with order and employee.
        /// </summary>
        /// <param name="order">Execution order.</param>
        /// <param name="employeeName">Employee name for this stage.</param>
        public PipelineStage(int order, string employeeName)
        {
            Order = order;
            EmployeeName = employeeName;
        }

        #endregion
    }
}
