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
    /// Model evaluation battery runs as freezable work. They belong to a tenant and to no lineage.
    /// </summary>
    public sealed class FreezableBatteryRuns : IFreezableWork
    {
        private const int _MaxRuns = 1000;

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.BatteryRun;

        private readonly DatabaseDriver _Database;
        private readonly BatteryRunService _Batteries;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="batteries">Stops a run.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FreezableBatteryRuns(DatabaseDriver database, BatteryRunService batteries)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Batteries = batteries ?? throw new ArgumentNullException(nameof(batteries));
        }

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            List<FreezableWorkItem> items = new List<FreezableWorkItem>();
            foreach (BatteryRunStatusEnum status in new[] { BatteryRunStatusEnum.Queued, BatteryRunStatusEnum.Running })
            {
                BatteryRunQuery query = new BatteryRunQuery { TenantId = reach.TenantId, Status = status, MaxResults = _MaxRuns };
                items.AddRange((await _Database.BatteryRuns.EnumerateAsync(query, token).ConfigureAwait(false)).Objects.Where(r => reach.Holds(r.TenantId, null, null))
                    .Select(r => new FreezableWorkItem { Kind = Kind, Id = r.Id, Title = "Evaluation of " + r.CaptainName, Status = r.Status.ToString(), Running = true }));
            }
            return items;
        }

        /// <inheritdoc />
        public Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentNullException.ThrowIfNull(freeze);
            return _Batteries.CancelAsync(item.Id, "Cancelled by freeze " + freeze.Id + ".", TimeSpan.Zero, token);
        }
    }
}
