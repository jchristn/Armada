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
    /// Stores and releases freezes, keeps the state of the lineages they hold in step, records an event and tells clients. It
    /// asks nobody for permission: FreezeService does, and LoopGuard needs none.
    /// </summary>
    public sealed class FreezeRegistry
    {
        /// <summary>
        /// Event written when a freeze is placed.
        /// </summary>
        public const string PlacedEventType = "freeze.placed";

        /// <summary>
        /// Event written when a freeze is released.
        /// </summary>
        public const string ReleasedEventType = "freeze.released";

        /// <summary>
        /// Told of every change, or null.
        /// </summary>
        public ILineageEvents? Events { get; set; } = null;

        private readonly string _Header = "[FreezeRegistry] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FreezeRegistry(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Store a freeze.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        public async Task<Freeze> PlaceAsync(Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            freeze = await _Database.Freezes.CreateAsync(freeze, token).ConfigureAwait(false);
            LineageTelemetry.Placed(freeze);
            _Logging.Warn(_Header + "freeze " + freeze.Id + " holds " + Describe(freeze) + (freeze.Cancel ? " and cancels its running work" : "") + ": " + freeze.Reason);
            if (freeze.Scope == FreezeScopeEnum.Lineage) await MarkLineageAsync(freeze.ScopeId!, true, token).ConfigureAwait(false);
            await RecordAsync(PlacedEventType, freeze, "Freeze of " + Describe(freeze) + " placed by " + (freeze.Guard != null ? "guard " + freeze.Guard : freeze.PlacedByEmployeeId ?? freeze.PlacedByUserId ?? "a person")
                + (freeze.PlacedFrom != null ? " from " + freeze.PlacedFrom : "") + ": " + freeze.Reason, freeze.PlacedByUserId, token).ConfigureAwait(false);
            return freeze;
        }

        /// <summary>
        /// Release a freeze.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="userId">The person who releases it.</param>
        /// <param name="from">Client it is released from.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was released before.</returns>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        public async Task<bool> ReleaseAsync(Freeze freeze, string? userId, string? from, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            DateTime now = DateTime.UtcNow;
            if (!await _Database.Freezes.ReleaseAsync(freeze.Id, userId, from, reason, now, token).ConfigureAwait(false)) return false;
            freeze.ReleasedUtc = now;
            freeze.ReleasedByUserId = userId;
            freeze.ReleasedFrom = from;
            freeze.ReleaseReason = reason;
            LineageTelemetry.Released(freeze);
            _Logging.Info(_Header + "freeze " + freeze.Id + " of " + Describe(freeze) + " was released");
            if (freeze.Scope == FreezeScopeEnum.Lineage) await ReleaseLineageAsync(freeze, token).ConfigureAwait(false);
            await RecordAsync(ReleasedEventType, freeze, "Freeze of " + Describe(freeze) + " released by " + (userId ?? "a person") + (from != null ? " from " + from : "") + (String.IsNullOrWhiteSpace(reason) ? "" : ": " + reason), userId, token).ConfigureAwait(false);
            return true;
        }

        private static string Describe(Freeze freeze)
        {
            if (freeze.Scope == FreezeScopeEnum.Server) return "the server";
            if (freeze.Scope == FreezeScopeEnum.Tenant) return "tenant " + freeze.TenantId;
            return (freeze.Scope == FreezeScopeEnum.Subtree ? "the team of " : freeze.Scope == FreezeScopeEnum.Lineage ? "lineage " : "employee ") + freeze.ScopeId;
        }

        private async Task ReleaseLineageAsync(Freeze freeze, CancellationToken token)
        {
            Lineage? lineage = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
            if (lineage == null) return;
            foreach (Freeze other in (await _Database.Freezes.EnumerateActiveAsync(freeze.TenantId, token).ConfigureAwait(false)).Where(f => f.Scope == FreezeScopeEnum.Lineage))
                if ((await _Database.Lineages.ReadAsync(other.ScopeId!, token).ConfigureAwait(false))?.RootLineageId == lineage.RootLineageId) return;
            await MarkLineageAsync(freeze.ScopeId!, false, token).ConfigureAwait(false);
        }

        private async Task MarkLineageAsync(string lineageId, bool frozen, CancellationToken token)
        {
            Lineage? lineage = await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage == null) return;
            foreach (string id in await _Database.Lineages.SetFrozenAsync(lineage.RootLineageId, frozen, token).ConfigureAwait(false))
                Events?.LineageChanged(new LineageChange { Id = id, TenantId = lineage.TenantId, RootLineageId = lineage.RootLineageId, State = frozen ? LineageStateEnum.Frozen : LineageStateEnum.Open });
        }

        private async Task RecordAsync(string type, Freeze freeze, string message, string? userId, CancellationToken token)
        {
            ArmadaEvent evt = new ArmadaEvent(type, message) { TenantId = freeze.TenantId, UserId = userId, EntityType = "freeze", EntityId = freeze.Id, LineageId = freeze.Scope == FreezeScopeEnum.Lineage ? freeze.ScopeId : null };
            try
            {
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not record " + type + " of " + freeze.Id + ": " + ex.Message);
            }
            Events?.FreezeChanged(new FreezeChange(freeze));
        }
    }
}
