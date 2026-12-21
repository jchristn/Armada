namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Says which duty a piece of work has: the one recorded with it, else the one its employee name stands for. A name
    /// becomes a duty here and nowhere else.
    /// </summary>
    public static class DutyResolver
    {
        /// <summary>
        /// The duty of a mission, or <see cref="DutyEnum.General"/> when it names no one or a custom employee.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static DutyEnum Of(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            return mission.Duty ?? OfName(mission.EmployeeName);
        }

        /// <summary>
        /// The duty of a mission, where one dispatched without an employee counts as <see cref="DutyEnum.Build"/>. It is
        /// routed, submits and is checked as a Build stage, and has no written output contract.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static DutyEnum OfOrBuild(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            return mission.Duty ?? OfNameOrBuild(mission.EmployeeName);
        }

        /// <summary>
        /// The duty of a mission summary, or <see cref="DutyEnum.General"/> when it names no one or a custom employee.
        /// </summary>
        /// <param name="summary">Mission summary.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when summary is null.</exception>
        public static DutyEnum Of(MissionSummary summary)
        {
            if (summary == null) throw new ArgumentNullException(nameof(summary));
            return summary.Duty ?? OfName(summary.EmployeeName);
        }

        /// <summary>
        /// The duty of a pipeline stage.
        /// </summary>
        /// <param name="stage">Pipeline stage.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when stage is null.</exception>
        public static DutyEnum Of(PipelineStage stage)
        {
            if (stage == null) throw new ArgumentNullException(nameof(stage));
            return stage.Duty ?? OfName(stage.EmployeeName);
        }

        /// <summary>
        /// The duty a stage outcome was recorded for.
        /// </summary>
        /// <param name="outcome">Stage outcome.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when outcome is null.</exception>
        public static DutyEnum Of(StageOutcome outcome)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            return outcome.Duty ?? OfName(outcome.EmployeeName);
        }

        /// <summary>
        /// The duty behind a name that arrives without a record: a captain's preferred or allowed employee, a probe task,
        /// a prompt preview.
        /// </summary>
        /// <param name="name">Employee name, or null.</param>
        /// <returns>The duty, or <see cref="DutyEnum.General"/> for a custom or blank name.</returns>
        public static DutyEnum OfName(string? name)
        {
            return LegacyPersonaDuties.BuiltInDutyOf(name) ?? DutyEnum.General;
        }

        /// <summary>
        /// The duty behind a name, where a blank name counts as <see cref="DutyEnum.Build"/>.
        /// </summary>
        /// <param name="name">Employee name, or null.</param>
        /// <returns>The duty.</returns>
        public static DutyEnum OfNameOrBuild(string? name)
        {
            return String.IsNullOrWhiteSpace(name) ? DutyEnum.Build : OfName(name);
        }

        /// <summary>
        /// Whether a captain may take work with a duty. A captain with no list takes every duty.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="duty">Duty of the work.</param>
        /// <returns>True when the captain may take it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captain is null.</exception>
        public static bool Allows(Captain captain, DutyEnum duty)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            return captain.AllowedDuties.Count == 0 || captain.AllowedDuties.Contains(duty);
        }
    }
}
