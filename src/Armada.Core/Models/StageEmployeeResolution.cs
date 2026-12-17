namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Who does a stage, with what duty, and what decided it.
    /// </summary>
    public class StageEmployeeResolution
    {
        #region Public-Members

        /// <summary>
        /// The employee, or null when none does it.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// Name to record with the work, or null when it names no one. A name that matches no employee is kept.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null when the work names neither an employee nor a duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// What decided.
        /// </summary>
        public StageEmployeeSourceEnum Source { get; set; } = StageEmployeeSourceEnum.None;

        /// <summary>
        /// The decision in words.
        /// </summary>
        public string Explanation { get; set; } = "";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record the decision on a mission.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public void ApplyTo(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            mission.EmployeeId = Employee?.Id;
            mission.EmployeeName = EmployeeName;
            mission.Duty = Duty;
            mission.RevisionId = null;
        }

        #endregion
    }
}
