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
    /// Fleet action runs as freezable work. They belong to a tenant and to no lineage.
    /// </summary>
    public sealed class FreezableFleetActionRuns : IFreezableWork
    {
        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.FleetActionRun;

        private readonly DatabaseDriver _Database;
        private readonly FleetActionRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="runner">Stops a run.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FreezableFleetActionRuns(DatabaseDriver database, FleetActionRunner runner)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            return (await _Database.FleetActionRuns.EnumerateUnfinishedAsync(token).ConfigureAwait(false)).Where(r => reach.Holds(r.TenantId, r.EmployeeId, null))
                .Select(r => new FreezableWorkItem { Kind = Kind, Id = r.Id, Title = r.ActionName, Status = r.Status.ToString(), Running = true, EmployeeId = r.EmployeeId }).ToList();
        }

        /// <inheritdoc />
        public async Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            FleetActionRun? run = await _Database.FleetActionRuns.ReadAsync(item.Id, token).ConfigureAwait(false);
            if (run == null || (run.Status != FleetActionRunStatusEnum.Pending && run.Status != FleetActionRunStatusEnum.Running)) return;
            await _Runner.CancelRunAsync(item.Id, token).ConfigureAwait(false);
        }
    }
}
