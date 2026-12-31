namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One Mission fleet action target to dispatch: the rendered prompt and how the voyage runs (pipeline, employee,
    /// approval snapshot, mission mode, and landing mode).
    /// </summary>
    public class FleetActionMissionDispatch
    {
        #region Public-Members

        /// <summary>
        /// Target vessel.
        /// </summary>
        public Vessel Vessel
        {
            get => _Vessel;
            set => _Vessel = value ?? throw new ArgumentNullException(nameof(Vessel));
        }

        /// <summary>
        /// Voyage and mission title.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// Rendered prompt, used as the mission description.
        /// </summary>
        public string Prompt { get; set; } = String.Empty;

        /// <summary>
        /// Optional pipeline identifier.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// Whether nobody named the pipeline: the runner chose it for a read-only action.
        /// </summary>
        public bool PipelineIsDefault { get; set; } = false;

        /// <summary>
        /// Optional employee name.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Identifier of that employee (emp_), or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for the employee's first.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The run's approval snapshot, or null.
        /// </summary>
        public RunApprovalOptions? ApprovalOptions { get; set; } = null;

        /// <summary>
        /// Mission mode; Audit and Research are read-only report missions.
        /// </summary>
        public MissionModeEnum MissionMode { get; set; } = MissionModeEnum.Implementation;

        /// <summary>
        /// Voyage landing mode, or null for the vessel's own.
        /// </summary>
        public LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// Where its missions stand, or null to open a lineage for them (AG-8.16).
        /// </summary>
        public LineagePosition? Lineage { get; set; } = null;

        #endregion

        #region Private-Members

        private Vessel _Vessel;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="vessel">Target vessel.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="vessel"/> is null.</exception>
        public FleetActionMissionDispatch(Vessel vessel)
        {
            _Vessel = vessel ?? throw new ArgumentNullException(nameof(vessel));
        }

        #endregion
    }
}
