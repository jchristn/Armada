namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Keeps the captains bound to a runtime login in step with its verified status (ML-3.3). When the login is SignedOut or
    /// Expired its idle captains are quarantined with <see cref="Reason"/> and no end time, so dispatch stops handing them
    /// work; a working captain is never interrupted and is held when it next goes idle. When the login verifies as SignedIn
    /// again, only the captains this gate quarantined are released; a manual, quota, crash or provider quarantine is never
    /// touched. Other statuses (Unverified, Unreachable, Error) change nothing. Thread safe when the database driver is.
    /// </summary>
    public static class RuntimeLoginCaptainGate
    {
        #region Public-Members

        /// <summary>
        /// Quarantine reason recorded on captains of a signed-out login.
        /// </summary>
        public static readonly string Reason = "runtime login signed out";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Quarantine or release a login's bound captains for its current status.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="login">The login, after its latest observation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What changed.</returns>
        /// <exception cref="ArgumentNullException">database or login is null.</exception>
        public static async Task<RuntimeLoginGateResult> ApplyAsync(DatabaseDriver database, RuntimeLogin login, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (login == null) throw new ArgumentNullException(nameof(login));
            RuntimeLoginGateResult result = new RuntimeLoginGateResult { LoginId = login.Id };
            bool signedOut = login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired;
            bool signedIn = login.Status == RuntimeLoginStatusEnum.SignedIn;
            if (!signedOut && !signedIn) return result;

            List<Captain> bound = await database.Captains.EnumerateByLoginAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
            foreach (Captain captain in bound)
            {
                token.ThrowIfCancellationRequested();
                if (signedOut) await QuarantineAsync(database, captain, result, token).ConfigureAwait(false);
                else await ReleaseAsync(database, captain, result, token).ConfigureAwait(false);
            }

            return result;
        }

        /// <summary>
        /// Whether a captain is held by this gate.
        /// </summary>
        /// <param name="captain">The captain.</param>
        /// <returns>True when quarantined with <see cref="Reason"/>.</returns>
        public static bool IsHeld(Captain? captain)
        {
            return captain != null && captain.State == CaptainStateEnum.Quarantined && String.Equals(captain.QuarantineReason, Reason, StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static async Task QuarantineAsync(DatabaseDriver database, Captain captain, RuntimeLoginGateResult result, CancellationToken token)
        {
            if (captain.State == CaptainStateEnum.Quarantined) return;
            if (captain.State != CaptainStateEnum.Idle || captain.ActiveMissionCount > 0 || captain.CurrentSessionId != null)
            {
                result.SkippedBusyCaptainIds.Add(captain.Id);
                return;
            }

            Captain current = captain;
            if (!String.IsNullOrEmpty(captain.TenantId))
            {
                if (!await database.Captains.TryReserveAsync(captain.TenantId!, captain.Id, CaptainStateEnum.Quarantined, token).ConfigureAwait(false))
                {
                    result.SkippedBusyCaptainIds.Add(captain.Id);
                    return;
                }

                Captain? reserved = await database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false);
                if (reserved == null) return;
                current = reserved;
            }

            current.State = CaptainStateEnum.Quarantined;
            current.QuarantineReason = Reason;
            current.QuarantineUntilUtc = null;
            current.LastUpdateUtc = DateTime.UtcNow;
            await database.Captains.UpdateAsync(current, token).ConfigureAwait(false);
            result.QuarantinedCaptainIds.Add(current.Id);
        }

        private static async Task ReleaseAsync(DatabaseDriver database, Captain captain, RuntimeLoginGateResult result, CancellationToken token)
        {
            if (!IsHeld(captain)) return;
            captain.State = CaptainStateEnum.Idle;
            captain.QuarantineReason = null;
            captain.QuarantineUntilUtc = null;
            captain.LastUpdateUtc = DateTime.UtcNow;
            await database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
            result.ReleasedCaptainIds.Add(captain.Id);
        }

        #endregion
    }
}
