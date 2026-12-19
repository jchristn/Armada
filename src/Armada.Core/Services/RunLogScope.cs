namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using Armada.Core.Models;

    /// <summary>
    /// The work that runs on this flow. The log exporter adds its ids to every line written meanwhile, so the lines of one
    /// lineage, mission or employee can be found together.
    /// </summary>
    public static class RunLogScope
    {
        private static readonly AsyncLocal<RunWork?> _Current = new AsyncLocal<RunWork?>();

        /// <summary>
        /// The work, or null when the flow belongs to none. An agent's call counts for the work of its run.
        /// </summary>
        public static RunWork? Current
        {
            get
            {
                if (_Current.Value != null) return _Current.Value;
                AgentAct? act = AgentActScope.Current;
                return act == null ? null : new RunWork { LineageId = act.LineageId, EmployeeId = act.EmployeeId, MissionId = act.MissionId, TurnId = act.TurnId };
            }
        }

        /// <summary>
        /// The lineage (lin_), or null when the flow belongs to none.
        /// </summary>
        public static string? LineageId => Current?.LineageId;

        /// <summary>
        /// Name the lineage of the work that follows.
        /// </summary>
        /// <param name="lineageId">Lineage, or null to keep the current one.</param>
        /// <returns>Dispose it to restore the previous one.</returns>
        public static IDisposable Push(string? lineageId)
        {
            return Push(new RunWork { LineageId = lineageId });
        }

        /// <summary>
        /// Name the work that follows. What it does not say stays as it is, unless it is other work.
        /// </summary>
        /// <param name="work">The work.</param>
        /// <returns>Dispose it to restore the previous one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when work is null.</exception>
        public static IDisposable Push(RunWork work)
        {
            ArgumentNullException.ThrowIfNull(work);
            RunWork? previous = _Current.Value;
            RunWork merged = work.Within(previous);
            if (merged.LineageId != null || merged.MissionId != null || merged.TurnId != null || merged.EmployeeId != null) _Current.Value = merged;
            return new AmbientScope(() => _Current.Value = previous);
        }
    }
}
