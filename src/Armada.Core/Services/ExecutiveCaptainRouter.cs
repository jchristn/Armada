namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The captains that may run a turn, in the order they are tried: the one the conversation names, else those of the
    /// executive's own routing (<see cref="CaptainTargetResolver"/> for the target, the priorities as missions read them, then
    /// any other captain where the executive allows that). Only runtimes whose tool calls Armada can hold are used.
    /// </summary>
    public static class ExecutiveCaptainRouter
    {
        #region Public-Members

        /// <summary>
        /// Runtimes with a read-only mode that Armada can enforce at launch and that still reach Armada's tools.
        /// </summary>
        public static IReadOnlyCollection<AgentRuntimeEnum> ReadOnlyRuntimes { get; } = new HashSet<AgentRuntimeEnum> { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the candidates of a turn.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings, for the server's selection strategy.</param>
        /// <param name="turn">Turn. The captain it names, when it names one, is the only candidate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The candidates, best first. Busy captains are among them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<Captain>> ReadCandidatesAsync(DatabaseDriver database, ArmadaSettings settings, Turn turn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(turn);
            if (!String.IsNullOrEmpty(turn.CaptainId))
            {
                Captain? named = await database.Captains.ReadAsync(turn.CaptainId, token).ConfigureAwait(false);
                return named == null ? new List<Captain>() : new List<Captain> { named };
            }

            Employee? executive = String.IsNullOrEmpty(turn.EmployeeId) ? null : await database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false);
            return Candidates(executive, turn, await database.Captains.EnumerateAsync(turn.TenantId, token).ConfigureAwait(false), settings);
        }

        /// <summary>
        /// The candidates of a turn that names no captain.
        /// </summary>
        /// <param name="executive">The executive, or null.</param>
        /// <param name="turn">Turn.</param>
        /// <param name="captains">The captains there are.</param>
        /// <param name="settings">Settings, for the server's selection strategy.</param>
        /// <returns>The candidates, best first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn, captains or settings is null.</exception>
        public static List<Captain> Candidates(Employee? executive, Turn turn, IEnumerable<Captain> captains, ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(turn);
            ArgumentNullException.ThrowIfNull(captains);
            ArgumentNullException.ThrowIfNull(settings);
            // A consult reads and never writes, so only a harness that can be held to reading answers it, and on a hosted Admiral only on a Harbor.
            if (turn.Kind == TurnKindEnum.Consult) captains = captains.Where(c => ReadOnlyRuntimes.Contains(c.Runtime) && !(settings.HostedMode && c.LaunchesOnAdmiral));
            List<Captain> usable = captains.Where(c => c.Active && CaptainThreadMcpPlanner.SupportsApprovalGating(c.Runtime)
                    && String.Equals(c.TenantId, turn.TenantId, StringComparison.Ordinal)
                    && (String.IsNullOrEmpty(c.UserId) || c.UserId == turn.UserId || c.UserId == executive?.OwnerUserId))
                .OrderBy(c => c.ActiveMissionCount + c.ActiveTurnCount).ThenBy(c => c.LastUpdateUtc).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();

            List<Captain> ordered = new List<Captain>();
            void Add(IEnumerable<Captain> source)
            {
                foreach (Captain captain in source)
                    if (!ordered.Contains(captain)) ordered.Add(captain);
            }

            CaptainRoutingResolution routing = CaptainTargetResolver.Resolve(new Mission { TenantId = turn.TenantId, UserId = turn.UserId }, null, executive, settings.EffectiveUsageSelection.Strategy);
            if (routing.Target != null) Add(CaptainTargetResolver.Candidates(routing.Target, usable));
            if (executive != null && executive.CaptainPriorities.Count > 0)
            {
                if (EmployeeCaptainPrioritySelector.Validate(executive) != null) return ordered;
                IEnumerable<EmployeeCaptainPriority> priorities = executive.PriorityAvailability == EmployeePriorityAvailabilityEnum.WaitForFirstPriority
                    ? executive.CaptainPriorities.Take(1) : executive.CaptainPriorities;
                foreach (EmployeeCaptainPriority priority in priorities) Add(usable.Where(c => EmployeeCaptainPrioritySelector.Matches(priority, c)));
                if (!EmployeeCaptainPrioritySelector.AllowsGeneralFallback(executive)) return ordered;
            }

            Add(usable);
            return ordered;
        }

        #endregion
    }
}
