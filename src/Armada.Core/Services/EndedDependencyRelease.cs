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
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Finds the missions that wait for a mission outside their voyage whose change will not land any more. One that Armada
    /// chained only because both touch the same files is released, or chained to the next older mission it overlaps. One
    /// whose dependency was chosen keeps waiting until a person says it may start without the change. Runs in every health
    /// cycle, so it also finds what ended while the Admiral was down. It starts nothing: the dispatcher does.
    /// </summary>
    internal sealed class EndedDependencyRelease
    {
        #region Internal-Members

        /// <summary>
        /// Recorded when Armada makes a mission wait for an overlapping one. Entity: the mission it waits for.
        /// </summary>
        internal const string ChainedEvent = "mission.overlap_chained";

        /// <summary>
        /// Recorded when a mission stops waiting for a change that will not land.
        /// </summary>
        internal const string ReleasedEvent = "mission.dependency_released";

        /// <summary>
        /// Asks a person. Null until the escalations start; until then such a mission only waits.
        /// </summary>
        internal IDependencyQuestions? Questions { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[EndedDependencyRelease] ";
        private const string _MissionEntity = "mission";
        private const int _MaxChain = 100;
        private readonly DatabaseDriver _Database;
        private readonly MissionTransitions _Transitions;
        private readonly Func<IMissionDispatchAdvisor?> _Advisor;
        private readonly Action _RequestDispatch;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="transitions">The checked transition.</param>
        /// <param name="advisor">The current dispatch advisor, which finds overlaps.</param>
        /// <param name="requestDispatch">Wakes the dispatcher.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal EndedDependencyRelease(DatabaseDriver database, MissionTransitions transitions, Func<IMissionDispatchAdvisor?> advisor, Action requestDispatch, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Transitions = transitions ?? throw new ArgumentNullException(nameof(transitions));
            _Advisor = advisor ?? throw new ArgumentNullException(nameof(advisor));
            _RequestDispatch = requestDispatch ?? throw new ArgumentNullException(nameof(requestDispatch));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Record that a stored mission waits only because it overlaps another one. Without the record the dependency counts as
        /// chosen, and a person is asked.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">The mission that waits.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal static async Task RecordChainAsync(DatabaseDriver database, Mission mission, CancellationToken token)
        {
            await database.Events.CreateAsync(NewEvent(ChainedEvent, "Waits for overlapping mission " + mission.DependsOnMissionId + ": " + mission.Title, mission, mission.DependsOnMissionId), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Settle the waiting missions whose dependency ended.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many stopped waiting for it.</returns>
        internal async Task<int> SweepAsync(CancellationToken token = default)
        {
            int released = 0;
            List<Mission> pending = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false);
            // Oldest first: a younger one can then be chained to an older one, never the other way round.
            foreach (Mission waiting in pending.Where(m => !String.IsNullOrEmpty(m.DependsOnMissionId)).OrderBy(m => m.CreatedUtc).ThenBy(m => m.Id, StringComparer.Ordinal))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    Mission? dependency = await _Database.Missions.ReadAsync(waiting.DependsOnMissionId!, token).ConfigureAwait(false);
                    string? reason = await EndedDependency.ReasonAsync(_Database, waiting, dependency, token).ConfigureAwait(false);
                    if (reason == null) continue;
                    bool chained = await IsOverlapChainAsync(waiting, token).ConfigureAwait(false);
                    if (!chained && (Questions == null || !await Questions.MayStartWithoutAsync(waiting, reason, token).ConfigureAwait(false))) continue;
                    if (await ReleaseAsync(waiting, reason, chained, token).ConfigureAwait(false)) released++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "mission " + waiting.Id + " still waits for " + waiting.DependsOnMissionId + ": " + ex.Message);
                }
            }

            if (released > 0) _RequestDispatch();
            return released;
        }

        #endregion

        #region Private-Methods

        private static ArmadaEvent NewEvent(string type, string message, Mission mission, string? entityId)
        {
            return new ArmadaEvent(type, message)
            {
                TenantId = mission.TenantId, UserId = mission.UserId, EntityType = _MissionEntity, EntityId = entityId,
                MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId
            };
        }

        private async Task<bool> IsOverlapChainAsync(Mission waiting, CancellationToken token)
        {
            EnumerationResult<ArmadaEvent> chains = await _Database.Events.EnumerateAsync(new EnumerationQuery { MissionId = waiting.Id, EventType = ChainedEvent, MaxResults = _MaxChain }, token).ConfigureAwait(false);
            return chains.Objects.Any(e => String.Equals(e.EntityId, waiting.DependsOnMissionId, StringComparison.Ordinal));
        }

        private async Task<bool> ReleaseAsync(Mission waiting, string reason, bool chained, CancellationToken token)
        {
            string? ended = waiting.DependsOnMissionId;
            string? next = chained ? await NextOverlapAsync(waiting, token).ConfigureAwait(false) : null;
            MissionTransitionRequest request = new MissionTransitionRequest
            {
                To = MissionStatusEnum.Pending,
                ExpectedLastUpdateUtc = waiting.LastUpdateUtc,
                Mutate = m => m.DependsOnMissionId = next
            };
            request.AllowedFrom.Add(MissionStatusEnum.Pending);
            // Changed since it was read: the next cycle looks again.
            if (!await _Transitions.TryTransitionAsync(waiting, request, token).ConfigureAwait(false)) return false;
            if (next != null) await RecordChainAsync(_Database, waiting, token).ConfigureAwait(false);
            string message = reason + (next != null ? " Mission " + waiting.Id + " now waits for overlapping mission " + next + "." : " Mission " + waiting.Id + " no longer waits for it.");
            await _Database.Events.CreateAsync(NewEvent(ReleasedEvent, message, waiting, ended), token).ConfigureAwait(false);
            _Logging.Info(_Header + message);
            return true;
        }

        // The next older active mission it overlaps, unless that one waits for this one.
        private async Task<string?> NextOverlapAsync(Mission waiting, CancellationToken token)
        {
            IMissionDispatchAdvisor? advisor = _Advisor();
            Vessel? vessel = advisor == null || String.IsNullOrEmpty(waiting.VesselId) ? null : await _Database.Vessels.ReadAsync(waiting.VesselId, token).ConfigureAwait(false);
            if (advisor == null || vessel == null) return null;

            // Of its own voyage only first stages count, as at dispatch: the stage after a mission takes over its branch.
            HashSet<string> excluded = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(waiting.VoyageId))
            {
                List<Mission> own = await _Database.Missions.EnumerateByVoyageAsync(waiting.VoyageId, token).ConfigureAwait(false);
                HashSet<string> ids = own.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
                excluded.UnionWith(own.Where(m => m.DependsOnMissionId != null && ids.Contains(m.DependsOnMissionId)).Select(m => m.Id));
            }

            string? next = await advisor.SuggestEarlierAsync(waiting, vessel, excluded, token).ConfigureAwait(false);
            string? step = next;
            for (int i = 0; step != null && i < _MaxChain; i++)
            {
                if (String.Equals(step, waiting.Id, StringComparison.Ordinal)) return null;
                step = (await _Database.Missions.ReadAsync(step, token).ConfigureAwait(false))?.DependsOnMissionId;
            }

            return step == null ? next : null;
        }

        #endregion
    }
}
