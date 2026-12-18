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
    using Armada.Core.Services.Hosting;
    using SyslogLogging;

    /// <summary>
    /// Landings that wait for the release of a freeze. They are stored, so they survive a restart, and running one again spends
    /// nobody's recovery allowance.
    /// </summary>
    public sealed class LandingHolds
    {
        /// <summary>
        /// Kind of the stored state.
        /// </summary>
        public const string StateKind = "landing-hold";

        /// <summary>
        /// Says whether a freeze holds a mission.
        /// </summary>
        public IFreezeGate Gate { get; set; }

        private readonly string _Header = "[LandingHolds] ";
        private readonly DatabaseDriver _Database;
        private readonly RecoveryStateStore _Store;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="gate">The gate, or null for the stored freezes.</param>
        /// <exception cref="ArgumentNullException">database or logging is null.</exception>
        public LandingHolds(DatabaseDriver database, LoggingModule logging, IFreezeGate? gate = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Store = new RecoveryStateStore(database, logging);
            Gate = gate ?? new FreezeGate(database);
        }

        /// <summary>
        /// The freeze that holds a mission, or null.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hold, or null.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public Task<FreezeHold?> FindAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return Gate.FindHoldAsync(mission.TenantId ?? "", mission.EmployeeId, mission.LineageId, token);
        }

        /// <summary>
        /// Hold the landing of a mission when a freeze holds the mission.
        /// </summary>
        /// <param name="mission">Mission whose work is ready to land.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the landing must wait.</returns>
        public async Task<bool> HoldAsync(Mission mission, CancellationToken token = default)
        {
            FreezeHold? hold = await FindAsync(mission, token).ConfigureAwait(false);
            if (hold == null) return false;
            if (await _Database.RecoveryState.ReadAsync(StateKind, mission.Id, token).ConfigureAwait(false) == null)
            {
                await _Store.SaveAsync(StateKind, mission.Id, new LandingHold { FreezeId = hold.FreezeId }, DateTime.UtcNow.AddYears(10), token).ConfigureAwait(false);
                await _Database.Events.CreateAsync(new ArmadaEvent("mission.landing_held", "The work of mission " + mission.Id + " lands when freeze " + hold.FreezeId + " is released")
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id, MissionId = mission.Id, VoyageId = mission.VoyageId, VesselId = mission.VesselId, CaptainId = mission.CaptainId
                }, token).ConfigureAwait(false);
            }
            _Logging.Info(_Header + "the landing of mission " + mission.Id + " waits for the release of freeze " + hold.FreezeId);
            return true;
        }

        /// <summary>
        /// Missions whose landing waits.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Mission ids.</returns>
        public async Task<HashSet<string>> EnumerateAsync(CancellationToken token = default)
        {
            return (await _Store.LoadAsync<LandingHold>(StateKind, token).ConfigureAwait(false)).Keys.ToHashSet(StringComparer.Ordinal);
        }

        /// <summary>
        /// Run the landings whose freeze was released.
        /// </summary>
        /// <param name="landing">Runs a landing, or null when this process lands nothing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many ran.</returns>
        public async Task<int> ResumeAsync(ILandingHost? landing, CancellationToken token = default)
        {
            if (landing == null) return 0;
            int resumed = 0;
            foreach (string id in await EnumerateAsync(token).ConfigureAwait(false))
            {
                Mission? mission = await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
                if (mission?.Status == MissionStatusEnum.WorkProduced)
                {
                    if (await FindAsync(mission, token).ConfigureAwait(false) != null) continue;
                    _Logging.Info(_Header + "landing mission " + id + " now that its freeze is released");
                    try
                    {
                        await landing.ResumeLandingAsync(id, token).ConfigureAwait(false);
                        resumed++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // The recovery of lost landings takes it from here.
                        _Logging.Warn(_Header + "landing mission " + id + " after the release failed: " + ex.Message);
                    }
                    // A freeze placed while it ran holds it again and keeps the entry.
                    Mission? after = await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
                    if (after?.Status == MissionStatusEnum.WorkProduced && await FindAsync(after, token).ConfigureAwait(false) != null) continue;
                }
                await _Store.DeleteAsync(StateKind, id, token).ConfigureAwait(false);
            }
            return resumed;
        }
    }
}
