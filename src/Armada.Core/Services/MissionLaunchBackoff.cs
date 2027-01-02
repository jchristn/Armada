namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Threading.Tasks;
    using System.Threading;
    using Armada.Core.BlackBox;
    using Armada.Core.Models;

    /// <summary>
    /// Launch failures per mission and the backoff they impose (RS-3.7), kept across a restart in the recovery state
    /// store, with the count of identical provisioning failures. The only owner of launch failure state.
    /// </summary>
    internal sealed class MissionLaunchBackoff
    {
        private static readonly TimeSpan _Retention = TimeSpan.FromDays(1);

        // A mission can wait for weeks between two provisioning failures, for a held branch for example, and the count must still
        // be there. Every save starts the time again; the limit only removes the rows of missions that never run again.
        private static readonly TimeSpan _ProvisionCountRetention = TimeSpan.FromDays(365);

        private readonly ConcurrentDictionary<string, MissionLaunchFailure> _Failures = new ConcurrentDictionary<string, MissionLaunchFailure>(StringComparer.Ordinal);
        private readonly RecoveryStateStore _Store;

        /// <summary>Instantiate.</summary>
        /// <param name="store">Recovery state store the failures persist to.</param>
        /// <exception cref="ArgumentNullException">Thrown when store is null.</exception>
        internal MissionLaunchBackoff(RecoveryStateStore store)
        {
            _Store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>The recorded launch failures of a mission, if any.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="failure">The failure record.</param>
        /// <returns>True when the mission has one.</returns>
        internal bool TryGet(string missionId, [NotNullWhen(true)] out MissionLaunchFailure? failure)
        {
            // A record without a failed launch only keeps the provisioning count over a wait. It imposes no backoff.
            if (_Failures.TryGetValue(missionId, out failure) && failure.Count > 0) return true;
            failure = null;
            return false;
        }

        /// <summary>
        /// Count one provisioning failure of a mission: one more when its cause is that of the last counted one, otherwise the
        /// first. Stored by the <see cref="SaveAsync"/> that follows <see cref="Record"/>.
        /// </summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="signature">The cause, without paths and ids.</param>
        /// <returns>Consecutive failures with this cause, this one included.</returns>
        internal int CountProvisionFailure(string missionId, string signature)
        {
            MissionLaunchFailure failure = _Failures.GetOrAdd(missionId, _ => new MissionLaunchFailure());
            bool same = String.Equals(failure.ProvisionSignature, signature, StringComparison.Ordinal);
            failure.ProvisionSignature = signature;
            failure.IdenticalProvisionFailures = same ? failure.IdenticalProvisionFailures + 1 : 1;
            return failure.IdenticalProvisionFailures;
        }

        /// <summary>End the count of identical provisioning failures, in memory and in the store. Failed launches stay.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <returns>Task.</returns>
        internal async Task ClearProvisionFailuresAsync(string missionId)
        {
            if (!_Failures.TryGetValue(missionId, out MissionLaunchFailure? failure) || failure.ProvisionSignature == null) return;
            failure.ProvisionSignature = null;
            failure.IdenticalProvisionFailures = 0;
            if (failure.Count > 0) await SaveAsync(missionId, failure).ConfigureAwait(false);
            else await ForgetAsync(missionId).ConfigureAwait(false);
        }

        /// <summary>Whether the last recorded failure of a mission had this reason, apart from paths and ids.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="reason">Failure reason.</param>
        /// <returns>True when it had.</returns>
        internal bool IsLastReason(string missionId, string reason)
        {
            return TryGet(missionId, out MissionLaunchFailure? failure)
                && String.Equals(BlackBoxFingerprint.NormalizeReason(failure.Reason), BlackBoxFingerprint.NormalizeReason(AsSentence(reason)), StringComparison.Ordinal);
        }

        /// <summary>Count one failed launch of a mission on a captain and set its next attempt time.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="captainId">Captain whose launch failed.</param>
        /// <param name="reason">Failure reason.</param>
        /// <param name="delaySeconds">Seconds until the next attempt.</param>
        /// <returns>The updated failure record.</returns>
        internal MissionLaunchFailure Record(string missionId, string captainId, string reason, out double delaySeconds)
        {
            MissionLaunchFailure failure = _Failures.AddOrUpdate(missionId,
                _ => new MissionLaunchFailure { Count = 1 },
                (_, existing) => { existing.Count++; return existing; });
            lock (failure.FailedCaptainIds) failure.FailedCaptainIds.Add(captainId);
            failure.Reason = AsSentence(reason);
            failure.LastUtc = DateTime.UtcNow;
            // 30s, 60s, 2m, 4m, then every 5 minutes.
            delaySeconds = Math.Min(300, 30 * Math.Pow(2, Math.Max(0, failure.Count - 1)));
            failure.NextAttemptUtc = DateTime.UtcNow.AddSeconds(delaySeconds);
            return failure;
        }

        /// <summary>Persist a mission's failure record. One that holds a provisioning count is kept beyond its backoff.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="failure">The failure record.</param>
        /// <returns>Task.</returns>
        internal async Task SaveAsync(string missionId, MissionLaunchFailure failure)
        {
            MissionLaunchFailure snapshot = new MissionLaunchFailure();
            snapshot.Count = failure.Count;
            snapshot.Reason = failure.Reason;
            snapshot.LastUtc = failure.LastUtc;
            snapshot.NextAttemptUtc = failure.NextAttemptUtc;
            snapshot.ProvisionSignature = failure.ProvisionSignature;
            snapshot.IdenticalProvisionFailures = failure.IdenticalProvisionFailures;
            lock (failure.FailedCaptainIds) snapshot.FailedCaptainIds = new HashSet<string>(failure.FailedCaptainIds, StringComparer.Ordinal);
            DateTime expiresUtc = snapshot.ProvisionSignature == null ? snapshot.NextAttemptUtc.Add(_Retention) : DateTime.UtcNow.Add(_ProvisionCountRetention);
            await _Store.SaveAsync(RecoveryStateKinds.LaunchFailure, missionId, snapshot, expiresUtc, CancellationToken.None).ConfigureAwait(false);
        }

        /// <summary>Forget a mission's failures, in memory and in the store.</summary>
        /// <param name="missionId">Mission ID.</param>
        /// <returns>Task.</returns>
        internal async Task ForgetAsync(string missionId)
        {
            if (_Failures.TryRemove(missionId, out MissionLaunchFailure? _))
                await _Store.DeleteAsync(RecoveryStateKinds.LaunchFailure, missionId, CancellationToken.None).ConfigureAwait(false);
        }

        /// <summary>
        /// Forget a mission's failed launches and their backoff, and keep its count of identical provisioning failures: a wait
        /// between two failures says nothing about their cause.
        /// </summary>
        /// <param name="missionId">Mission ID.</param>
        /// <returns>Task.</returns>
        internal async Task ForgetLaunchesAsync(string missionId)
        {
            if (!_Failures.TryGetValue(missionId, out MissionLaunchFailure? failure)) return;
            if (failure.ProvisionSignature == null)
            {
                await ForgetAsync(missionId).ConfigureAwait(false);
                return;
            }

            MissionLaunchFailure kept = ProvisionCountOf(failure);
            _Failures[missionId] = kept;
            await SaveAsync(missionId, kept).ConfigureAwait(false);
        }

        /// <summary>
        /// Load the failures a previous run left. Failed launches are forgotten a day after their backoff, also when the row is
        /// still there for its provisioning count.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task LoadAsync(CancellationToken token)
        {
            foreach (KeyValuePair<string, MissionLaunchFailure> failure in await _Store.LoadAsync<MissionLaunchFailure>(RecoveryStateKinds.LaunchFailure, token).ConfigureAwait(false))
            {
                failure.Value.FailedCaptainIds = new HashSet<string>(failure.Value.FailedCaptainIds ?? new HashSet<string>(), StringComparer.Ordinal);
                bool launchesExpired = failure.Value.ProvisionSignature != null && failure.Value.NextAttemptUtc.Add(_Retention) <= DateTime.UtcNow;
                _Failures[failure.Key] = launchesExpired ? ProvisionCountOf(failure.Value) : failure.Value;
            }
        }

        private static MissionLaunchFailure ProvisionCountOf(MissionLaunchFailure failure) => new MissionLaunchFailure
        {
            ProvisionSignature = failure.ProvisionSignature,
            IdenticalProvisionFailures = failure.IdenticalProvisionFailures
        };

        private static string AsSentence(string reason) => reason.Trim().TrimEnd('.') + ".";
    }
}
