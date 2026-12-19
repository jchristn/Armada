namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a run is doing, for its log lines and its spans: ids and the duty, and never what was said. Immutable.
    /// </summary>
    public sealed class RunWork
    {
        /// <summary>
        /// Lineage (lin_), or null.
        /// </summary>
        public string? LineageId { get; init; } = null;

        /// <summary>
        /// Employee (emp_), or null.
        /// </summary>
        public string? EmployeeId { get; init; } = null;

        /// <summary>
        /// Mission (msn_), or null.
        /// </summary>
        public string? MissionId { get; init; } = null;

        /// <summary>
        /// Turn, or null.
        /// </summary>
        public string? TurnId { get; init; } = null;

        /// <summary>
        /// Duty, or null.
        /// </summary>
        public DutyEnum? Duty { get; init; } = null;

        /// <summary>
        /// The work of a mission.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The work.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static RunWork Of(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return new RunWork { LineageId = mission.LineageId, EmployeeId = mission.EmployeeId, MissionId = mission.Id, Duty = DutyResolver.Of(mission) };
        }

        /// <summary>
        /// The work of a turn.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <returns>The work.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public static RunWork Of(Turn turn)
        {
            ArgumentNullException.ThrowIfNull(turn);
            return new RunWork { LineageId = turn.LineageId, EmployeeId = turn.EmployeeId, TurnId = turn.Id, Duty = turn.Kind == TurnKindEnum.Report ? DutyEnum.Manage : DutyEnum.Converse };
        }

        /// <summary>
        /// The run behind a call.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The work.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public static RunWork Of(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return new RunWork { LineageId = caller.LineageId, EmployeeId = caller.EmployeeId, MissionId = caller.MissionId, TurnId = caller.TurnId };
        }

        /// <summary>
        /// This work, with what it does not say taken from other work.
        /// </summary>
        /// <param name="outer">The work around it, or null.</param>
        /// <returns>The work.</returns>
        public RunWork Within(RunWork? outer)
        {
            // Another lineage, mission or turn is other work, and nothing of it belongs to this.
            if (outer == null || Differs(LineageId, outer.LineageId) || Differs(MissionId, outer.MissionId) || Differs(TurnId, outer.TurnId)) return this;
            return new RunWork
            {
                LineageId = Own(LineageId, outer.LineageId), EmployeeId = Own(EmployeeId, outer.EmployeeId), MissionId = Own(MissionId, outer.MissionId),
                TurnId = Own(TurnId, outer.TurnId), Duty = Duty ?? outer.Duty
            };
        }

        private static bool Differs(string? own, string? outer)
        {
            return !String.IsNullOrEmpty(own) && !String.IsNullOrEmpty(outer) && !String.Equals(own, outer, StringComparison.Ordinal);
        }

        private static string? Own(string? own, string? outer)
        {
            return String.IsNullOrEmpty(own) ? outer : own;
        }
    }
}
