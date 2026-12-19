namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Who takes a step on a finding.
    /// </summary>
    public sealed class FindingActor
    {
        /// <summary>
        /// Employee (emp_), or null for a person.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Person (usr_), or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Mission whose run takes it (msn_), or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The caller of a route or a tool.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The actor.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        public static FindingActor Of(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return new FindingActor { EmployeeId = caller.EmployeeId, UserId = caller.EmployeeId == null ? caller.UserId : null, MissionId = caller.MissionId };
        }

        /// <summary>
        /// The run of a mission.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The actor.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static FindingActor Of(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return new FindingActor { EmployeeId = mission.EmployeeId, MissionId = mission.Id };
        }
    }
}
