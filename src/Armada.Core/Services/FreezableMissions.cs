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

    /// <summary>
    /// Missions as freezable work. A running one is stopped the way a recall stops it: its uncommitted work is committed to its
    /// branch before the dock is reclaimed. One that has not started, that waits for an answer, or whose landing waits, is only held.
    /// </summary>
    public sealed class FreezableMissions : IFreezableWork
    {
        private static readonly MissionStatusEnum[] _Running = { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Testing, MissionStatusEnum.Verifying };

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.Mission;

        private readonly DatabaseDriver _Database;
        private readonly ICaptainService _Captains;
        private readonly IMissionService? _Missions;
        private readonly LandingHolds _Landings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="captains">Stops a mission.</param>
        /// <param name="missions">Stops the checks of a completion that still runs, or null.</param>
        /// <param name="landings">Landings that wait.</param>
        /// <exception cref="ArgumentNullException">database, captains or landings is null.</exception>
        public FreezableMissions(DatabaseDriver database, ICaptainService captains, IMissionService? missions, LandingHolds landings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Captains = captains ?? throw new ArgumentNullException(nameof(captains));
            _Missions = missions;
            _Landings = landings ?? throw new ArgumentNullException(nameof(landings));
        }

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            List<FreezableWorkItem> items = new List<FreezableWorkItem>();
            foreach (MissionStatusEnum status in _Running.Append(MissionStatusEnum.Pending).Append(MissionStatusEnum.WaitingForApproval).Append(MissionStatusEnum.WorkProduced))
            {
                List<Mission> missions = (await _Database.Missions.EnumerateByStatusAsync(status, token).ConfigureAwait(false)).Where(m => reach.Holds(m.TenantId, m.EmployeeId, m.LineageId)).ToList();
                if (status == MissionStatusEnum.WorkProduced && missions.Count > 0)
                {
                    HashSet<string> waiting = await _Landings.EnumerateAsync(token).ConfigureAwait(false);
                    missions = missions.Where(m => waiting.Contains(m.Id)).ToList();
                }
                items.AddRange(missions.Select(m => new FreezableWorkItem
                {
                    Kind = Kind, Id = m.Id, Title = m.Title, Status = m.Status.ToString(), Running = _Running.Contains(status), EmployeeId = m.EmployeeId, LineageId = m.LineageId
                }));
            }
            return items;
        }

        /// <inheritdoc />
        public async Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(freeze);
            OperatorStopContext stop = new OperatorStopContext("freeze " + freeze.Id + (freeze.PlacedFrom != null ? " (" + freeze.PlacedFrom + ")" : ""), freeze.PlacedByUserId);
            await _Captains.RecallMissionAsync(item.Id, stop, token).ConfigureAwait(false);
            _Missions?.StopCompletionCommands(item.Id);
        }
    }
}
