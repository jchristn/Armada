namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Pushes that nobody can confirm, because the Harbor that made them is gone or the registry gives no answer. A person is asked
    /// to declare such a push lost, which ends the release and keeps the version from being pushed again. A Harbor that comes back
    /// corrects the record and pushes nothing.
    /// </summary>
    public sealed class LostPushes
    {
        private const int _ReconcilePerPass = 20;
        private static readonly TimeSpan _AskAgain = TimeSpan.FromMinutes(5);
        private readonly ReleaseParts _Parts;
        private readonly TimeProvider _Time;
        private readonly ConcurrentDictionary<string, DateTime> _NextAsk = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="parts">The services of a release.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">parts is null.</exception>
        public LostPushes(ReleaseParts parts, TimeProvider? time = null)
        {
            _Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            _Time = time ?? TimeProvider.System;
        }

        /// <summary>
        /// Whether a push began and it is not known whether it arrived.
        /// </summary>
        /// <param name="intent">Publish intent.</param>
        /// <returns>True when it is not known.</returns>
        /// <exception cref="ArgumentNullException">intent is null.</exception>
        public static bool IsUnknown(PublishIntent intent)
        {
            ArgumentNullException.ThrowIfNull(intent);
            return intent.PushStartedUtc.HasValue && (intent.State == PublishIntentStateEnum.Intent || intent.State == PublishIntentStateEnum.Partial);
        }

        /// <summary>
        /// Ask a person about the lost push of a release, or take the question back when it has an answer of its own again.
        /// </summary>
        /// <param name="run">A release in its Publish stage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">run is null.</exception>
        public async Task RefreshAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ReleaseApproval? open = await OpenCardAsync(run, token).ConfigureAwait(false);
            List<PublishIntent> unknown = await UnknownAsync(run, token).ConfigureAwait(false);
            string? why = unknown.Count == 0 ? null : await WhyAsync(run, unknown, token).ConfigureAwait(false);
            if (why == null)
            {
                if (open != null) await _Parts.Approvals.TryCloseAsync(open, ReleaseApprovalStateEnum.Closed, null, null, null, "The question about the lost push is not needed any more.", token).ConfigureAwait(false);
                return;
            }

            if (open == null) await _Parts.Approvals.OpenLostPushAsync(run, unknown, await RegistriesAsync(unknown, token).ConfigureAwait(false), why, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Why the lost push of a release still needs a person, or null when Armada can find out by itself.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">run is null.</exception>
        public async Task<string?> WhyAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            List<PublishIntent> unknown = await UnknownAsync(run, token).ConfigureAwait(false);
            return unknown.Count == 0 ? null : await WhyAsync(run, unknown, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask each registry about the pushes nobody knows of, and mark those it does not hold as possibly published.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="reason">Why a person declares them lost.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The versions that were declared lost. Empty when the registries hold all of them.</returns>
        /// <exception cref="ArgumentNullException">run is null.</exception>
        public async Task<List<string>> DeclareAsync(ReleaseRun run, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            List<string> lost = new List<string>();
            foreach (PublishIntent intent in await UnknownAsync(run, token).ConfigureAwait(false))
            {
                PackageRegistry? registry = await _Parts.Database.Registries.ReadAsync(intent.TenantId, intent.RegistryId, token).ConfigureAwait(false);
                if (registry != null)
                {
                    RegistryProbeResult probe = await _Parts.Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
                    if (_Parts.Intents.IsThere(intent, registry, probe) && (await _Parts.Intents.SettleAsync(intent, registry, probe, false, token).ConfigureAwait(false)).Settlement == PublishSettlementEnum.AlreadyPublished) continue;
                }

                if (!await _Parts.Intents.DeclareLostAsync(intent, registry ?? new PackageRegistry { Id = intent.RegistryId, Name = intent.RegistryId }, reason, token).ConfigureAwait(false))
                    throw new OrganizationRefusedException("Conflict", "The push of " + intent.Package + " " + intent.Version + " moved meanwhile. Look at the release again.");
                lost.Add(intent.Package + " " + intent.Version);
            }

            return lost;
        }

        /// <summary>
        /// Ask the Harbors that are connected again about pushes that were declared lost, and correct what is written about them.
        /// Nothing is pushed.
        /// </summary>
        /// <param name="conductor">Holds and stores the releases.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were settled.</returns>
        /// <exception cref="ArgumentNullException">conductor is null.</exception>
        public async Task<int> ReconcileAsync(ReleaseConductor conductor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conductor);
            int settled = 0;
            foreach (PublishIntent found in await _Parts.Database.PublishIntents.EnumerateLostAsync(_Parts.Hosts.Connected(), _ReconcilePerPass, token).ConfigureAwait(false))
            {
                if (_NextAsk.TryGetValue(found.Id, out DateTime next) && next > Now()) continue;
                _NextAsk[found.Id] = Now() + _AskAgain;
                try
                {
                    using (await conductor.HoldAsync(found.ReleaseId, token).ConfigureAwait(false))
                    {
                        ReleaseRun? run = await _Parts.Database.ReleaseRuns.ReadAsync(found.ReleaseId, token).ConfigureAwait(false);
                        PublishIntent? intent = await _Parts.Database.PublishIntents.ReadAsync(found.Id, token).ConfigureAwait(false);
                        if (run == null || run.State == ReleaseRunStateEnum.Running || intent == null || !intent.IsDeclaredLost) continue;
                        string? said = await ReconcileAsync(run, intent, token).ConfigureAwait(false);
                        if (said == null) continue;
                        settled++;
                        _NextAsk.TryRemove(found.Id, out _);
                        await conductor.SaveAsync(run, said, CancellationToken.None).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException || ex is TimeoutException)
                {
                    // The Harbor left again or could not say. It is asked later.
                    _Parts.Logging.Warn("[LostPushes] " + found.Id + " could not be settled: " + ex);
                }
            }

            return settled;
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private async Task<string?> ReconcileAsync(ReleaseRun run, PublishIntent intent, CancellationToken token)
        {
            PackageRegistry? registry = await _Parts.Database.Registries.ReadAsync(intent.TenantId, intent.RegistryId, token).ConfigureAwait(false);
            if (registry == null || run.HarborId == null) return null;
            string what = intent.Package + " " + intent.Version;
            try
            {
                await _Parts.Missions.StopAsync(run.PublishMissionId, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                // The Harbor stops its process below, and nothing lets it push.
                _Parts.Logging.Warn("[LostPushes] mission " + run.PublishMissionId + " was not stopped: " + ex.Message);
            }

            // The Harbor closes the push first, so that it cannot begin or go on after the registry was asked.
            if (await _Parts.Publisher.SettleAsync(run, registry, intent, token).ConfigureAwait(false) != null) return null;
            RegistryProbeResult probe = await _Parts.Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
            if (PublishIntentRules.Matches(intent, probe) == true && await _Parts.Intents.ConfirmAsync(intent, registry, token).ConfigureAwait(false))
                return "The Harbor is back. " + registry.Name + " holds " + what + ", so the push had arrived. Retry the release to finish it, or withdraw it.";
            if (intent.PushedUtc.HasValue) return "The Harbor is back and says that it pushed " + what + ". Retry the release to ask " + registry.Name + " for it.";
            if (probe.State == RegistryVersionStateEnum.Absent && !probe.RemovedForever && intent.Parts.All(p => p.State != PublishIntentPartStateEnum.Pushed)
                && await _Parts.Intents.TryFreeLostAsync(intent, registry, "The Harbor is back. Its push of " + what + " is over and " + registry.Name + " does not hold it.", token).ConfigureAwait(false))
                return "The Harbor is back. " + what + " never arrived at " + registry.Name + ", so its version is free again.";
            return null;
        }

        private async Task<ReleaseApproval?> OpenCardAsync(ReleaseRun run, CancellationToken token)
        {
            return (await _Parts.Database.ReleaseApprovals.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).FirstOrDefault(a => a.Kind == ReleaseApprovalKindEnum.LostPush && a.State == ReleaseApprovalStateEnum.Open);
        }

        private async Task<List<PublishIntent>> UnknownAsync(ReleaseRun run, CancellationToken token)
        {
            return (await _Parts.Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(IsUnknown).ToList();
        }

        private async Task<string?> WhyAsync(ReleaseRun run, List<PublishIntent> unknown, CancellationToken token)
        {
            string what = String.Join(", ", unknown.Select(i => i.Package + " " + i.Version));
            if (run.HarborId != null)
            {
                try
                {
                    await _Parts.Hosts.HarborAsync(run.HarborId, run.TenantId, token).ConfigureAwait(false);
                }
                catch (ReleaseBlockedException ex)
                {
                    // A Harbor that only restarts is back before the registry had its time.
                    if (unknown.All(i => Now() - i.PushStartedUtc!.Value < TimeSpan.FromMinutes(_Parts.Settings.Publishing.SettleMinutes))) return null;
                    return "A push of " + what + " began and nobody knows whether it arrived. " + ex.Message;
                }
            }

            return run.State == ReleaseRunStateEnum.WaitingForPerson || run.State == ReleaseRunStateEnum.Failed ? "A push of " + what + " began and nobody knows whether it arrived. " + run.Message : null;
        }

        private async Task<List<PackageRegistry>> RegistriesAsync(List<PublishIntent> intents, CancellationToken token)
        {
            List<PackageRegistry> registries = new List<PackageRegistry>();
            foreach (PublishIntent intent in intents.DistinctBy(i => i.RegistryId))
                if (await _Parts.Database.Registries.ReadAsync(intent.TenantId, intent.RegistryId, token).ConfigureAwait(false) is PackageRegistry registry) registries.Add(registry);
            return registries;
        }
    }
}
