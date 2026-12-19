namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor row about scratch workspaces near their size limit and scratch storage near the tenant's entitlement
    /// (AG-6.8, AG-6.23). Sizes are those of the last maintenance pass.
    /// </summary>
    internal sealed class ScratchStorageCheck
    {
        /// <summary>
        /// Share of a limit, in percent, from which the row warns.
        /// </summary>
        internal const int WarnPercent = 80;

        private const int _MaxRead = 500;
        private const int _MaxNamed = 10;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings.</param>
        internal ScratchStorageCheck(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Read the row for a caller: every tenant's workspaces for a global admin of an Admiral its owner runs, else the
        /// tenant's.
        /// </summary>
        /// <param name="caller">Signed-in caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row.</returns>
        internal async Task<DoctorCheckResult> InspectAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string? tenantId = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
            List<ScratchWorkspace> open = (await _Database.ScratchWorkspaces.EnumerateOpenAsync(_MaxRead, token).ConfigureAwait(false))
                .Where(w => tenantId == null || String.Equals(w.TenantId, tenantId, StringComparison.Ordinal)).ToList();
            List<string> near = open.Where(w => IsNear(w.BytesUsed, w.MaxBytes)).Select(w => w.Id + " (" + Percent(w.BytesUsed, w.MaxBytes) + "% of its limit)").ToList();

            string? own = tenantId ?? caller.TenantId;
            TenantEntitlements? entitlements = String.IsNullOrEmpty(own) ? null : await _Database.Tenants.ReadEntitlementsAsync(own, token).ConfigureAwait(false);
            if (entitlements?.MaxScratchStorageBytes != null)
            {
                long used = await _Database.ScratchWorkspaces.SumBytesAsync(own!, token).ConfigureAwait(false);
                if (IsNear(used, entitlements.MaxScratchStorageBytes.Value)) near.Insert(0, "the tenant's scratch storage (" + Percent(used, entitlements.MaxScratchStorageBytes.Value) + "% of its entitlement)");
            }

            if (near.Count == 0)
                return new DoctorCheckResult { Name = DoctorCheckNames.ScratchStorage, Status = DoctorCheckStatusEnum.Pass, Message = open.Count + " open scratch workspaces, none near its limit." };
            string named = String.Join(", ", near.Take(_MaxNamed)) + (near.Count > _MaxNamed ? " and " + (near.Count - _MaxNamed) + " more" : "");
            return new DoctorCheckResult
            {
                Name = DoctorCheckNames.ScratchStorage,
                Status = DoctorCheckStatusEnum.Warn,
                Message = "Near the limit: " + named + ". Clean a workspace with armada scratch clean <id>, or raise scratch.maxBytes."
            };
        }

        private static bool IsNear(long used, long limit)
        {
            return limit > 0 && Percent(used, limit) >= WarnPercent;
        }

        private static long Percent(long used, long limit)
        {
            return limit <= 0 ? 0 : (long)(used * 100.0 / limit);
        }
    }
}
