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
    /// Check runs as freezable work. One that belongs to a mission has the employee and the lineage of the mission.
    /// </summary>
    public sealed class FreezableCheckRuns : IFreezableWork
    {
        private const int _MaxRuns = 1000;

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.CheckRun;

        private readonly DatabaseDriver _Database;
        private readonly CheckRunService _CheckRuns;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="checkRuns">Stops a check run.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FreezableCheckRuns(DatabaseDriver database, CheckRunService checkRuns)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _CheckRuns = checkRuns ?? throw new ArgumentNullException(nameof(checkRuns));
        }

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            CheckRunQuery query = new CheckRunQuery { TenantId = reach.TenantId, Status = CheckRunStatusEnum.Running, Source = CheckRunSourceEnum.Armada, MaxResults = _MaxRuns };
            List<FreezableWorkItem> items = new List<FreezableWorkItem>();
            foreach (CheckRun run in (await _Database.CheckRuns.EnumerateAsync(query, token).ConfigureAwait(false)).Objects)
            {
                Mission? mission = run.MissionId == null ? null : await _Database.Missions.ReadAsync(run.MissionId, token).ConfigureAwait(false);
                if (!reach.Holds(run.TenantId, mission?.EmployeeId, mission?.LineageId)) continue;
                items.Add(new FreezableWorkItem
                {
                    Kind = Kind, Id = run.Id, Title = String.IsNullOrWhiteSpace(run.Label) ? run.Type.ToString() : run.Label!, Status = run.Status.ToString(), Running = true, EmployeeId = mission?.EmployeeId, LineageId = mission?.LineageId
                });
            }
            return items;
        }

        /// <inheritdoc />
        public Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(freeze);
            return _CheckRuns.CancelAsync(item.Id, "Cancelled by freeze " + freeze.Id + ".", token);
        }
    }
}
