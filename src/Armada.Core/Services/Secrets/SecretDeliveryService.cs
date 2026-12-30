namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Carries delivery plans out on the Admiral (AG-8.5): the values it holds go to the one process or Harbor the plan names,
    /// each delivery is a row of secret_uses, and the redactor knows every value first. Thread safe.
    /// </summary>
    public sealed class SecretDeliveryService : ISecretDeliveryService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretProvider? _Provider;
        private readonly SecretMaterialBuilder _Builder;
        private readonly ConcurrentDictionary<string, SecretResolution> _Leases = new ConcurrentDictionary<string, SecretResolution>(StringComparer.Ordinal);

        #endregion

        #region Public-Members

        /// <summary>
        /// Tells a Harbor which value to keep out of its log before a run there fetches it, or null: such a run then fetches none.
        /// </summary>
        public IHarborSecretWatch? HarborWatch { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="provider">Reads the references of the Admiral's host, or null when there is no vault.</param>
        /// <param name="builder">Lays values out for a process, or null for the default.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public SecretDeliveryService(DatabaseDriver database, ISecretProvider? provider, SecretMaterialBuilder? builder = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Provider = provider;
            _Builder = builder ?? new SecretMaterialBuilder(provider);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<SecretRunMaterial> PrepareAsync(SecretDeliveryPlan plan, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            using Activity? activity = VaultTelemetry.StartDelivery(plan);
            SecretRunMaterial material = plan.Run.HarborId == null
                ? await _Builder.BuildAsync(plan.Run.TenantId, plan.Run.RunId, plan.Deliveries, null, token).ConfigureAwait(false)
                : await _Builder.BuildForHarborAsync(plan.Run.TenantId, plan.Run.RunId, plan.Deliveries, token).ConfigureAwait(false);
            if (material.Failed.Count > 0) activity?.SetStatus(ActivityStatusCode.Error, String.Join(",", material.Failed.Select(f => f.Reason).Distinct()));
            foreach (SecretWithheld failed in material.Failed) SecretDeliveryTelemetry.RecordWithheld(failed.Reason, plan.Run.Kind);
            return material;
        }

        /// <inheritdoc />
        public async Task<List<SecretUse>> RecordAsync(SecretDeliveryPlan plan, IReadOnlyList<SecretDelivery> deliveries, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ArgumentNullException.ThrowIfNull(deliveries);
            SecretRun run = plan.Run;
            List<SecretUse> uses = new List<SecretUse>();
            foreach (IGrouping<string, SecretDelivery> grant in deliveries.GroupBy(d => d.GrantId, StringComparer.Ordinal))
            {
                SecretDelivery first = grant.First();
                SecretUse use = new SecretUse
                {
                    TenantId = run.TenantId, GrantId = first.GrantId, SecretId = first.Reference.SecretId ?? "", SecretName = first.SecretName, RunKind = run.Kind, RunId = run.RunId,
                    MissionId = run.MissionId, VesselId = run.VesselId, RegistryId = run.RegistryId, HarborId = run.HarborId, DeliveryMode = first.Mode,
                    VariableName = String.Join(", ", grant.Select(d => d.VariableName).Where(v => !String.IsNullOrEmpty(v)).Distinct(StringComparer.Ordinal)), ToolServerId = first.ToolServerId,
                    EmployeeId = run.EmployeeId, LineageId = run.LineageId
                };
                if (use.VariableName.Length == 0) use.VariableName = null;
                uses.Add(await _Database.SecretUses.CreateAsync(use, token).ConfigureAwait(false));
                await _Database.SecretGrants.TouchAsync(first.GrantId, use.CreatedUtc, token).ConfigureAwait(false);
                SecretDeliveryTelemetry.RecordDelivery(first.Mode, run.Kind);
            }

            return uses;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> BrokerAsync(SecretDeliveryPlan plan, string grantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            if (String.IsNullOrEmpty(grantId)) throw new ArgumentNullException(nameof(grantId));
            SecretDelivery delivery = plan.Brokered.FirstOrDefault(d => d.GrantId == grantId) ?? throw new ArgumentException("The run may not use grant " + grantId + " through a tool.", nameof(grantId));
            SecretResolution resolution = await ReadAsync(plan.Run, delivery, token).ConfigureAwait(false);
            if (resolution.IsAvailable && resolution.Value != null) await RecordAsync(plan, new List<SecretDelivery> { delivery }, token).ConfigureAwait(false);
            return resolution;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> FetchAsync(SecretDeliveryPlan plan, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            SecretRun run = plan.Run;
            SecretDelivery delivery = plan.Deliveries.FirstOrDefault(d => d.FromAdmiral && d.ToolServerId == null) ?? throw new ArgumentException("The plan allows no value that the Admiral holds.", nameof(plan));
            string lease = run.RunId + "/" + delivery.GrantId;
            if (!_Leases.TryGetValue(lease, out SecretResolution? resolution))
            {
                resolution = await ReadAsync(run, delivery, token).ConfigureAwait(false);
                if (!resolution.IsAvailable || resolution.Value == null) return resolution;
                if (delivery.Reference.Source == SecretSourceEnum.Leased) _Leases[lease] = resolution;
            }

            if (run.HarborId != null)
            {
                // The Harbor writes the output of the run to its own log, so it has to know the value before the run does.
                string? cannot = HarborWatch == null ? "Harbor " + run.HarborId + " cannot be told which value to remove from its log." : await HarborWatch.WatchAsync(run.HarborId, new HarborSecret
                {
                    GrantId = delivery.GrantId, TenantId = run.TenantId, RunId = "fetch-" + run.RunId, Name = delivery.SecretName, VariableName = "ARMADA_FETCHED_SECRET", Value = resolution.Value
                }, token).ConfigureAwait(false);
                if (cannot != null) return SecretResolution.Unavailable(delivery.Reference, SecretResolutionStateEnum.WrongHost, cannot);
            }

            // Without a variable: the run asked for the value and was not handed it at its start.
            SecretDelivery fetched = new SecretDelivery { GrantId = delivery.GrantId, SecretName = delivery.SecretName, Reference = delivery.Reference, Mode = delivery.Mode };
            await RecordAsync(plan, new List<SecretDelivery> { fetched }, token).ConfigureAwait(false);
            return resolution;
        }

        /// <inheritdoc />
        public async Task<int> WatchAgainAsync(string tenantId, string runId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(runId)) return 0;
            EnumerationResult<SecretUse> uses = await _Database.SecretUses.EnumerateAsync(new SecretUseQuery { TenantId = tenantId, RunId = runId, MaxResults = 1000 }, token).ConfigureAwait(false);
            int watched = 0;
            foreach (SecretUse use in uses.Objects.DistinctBy(u => u.SecretId)) if (await RestoreAsync(use, null, token).ConfigureAwait(false)) watched++;
            return watched;
        }

        /// <summary>
        /// Say that a run ended: its uses are closed and its values are watched for a day longer.
        /// </summary>
        /// <param name="runId">The mission, the check run or the conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task EndRunAsync(string runId, CancellationToken token = default)
        {
            DateTime now = DateTime.UtcNow;
            await _Database.SecretUses.EndAsync(runId, now, token).ConfigureAwait(false);
            DeliveredSecrets.EndRun(runId, now);
            foreach (string lease in _Leases.Keys.Where(k => k.StartsWith(runId + "/", StringComparison.Ordinal)).ToList())
            {
                if (!_Leases.TryRemove(lease, out SecretResolution? resolution) || _Provider == null) continue;
                try
                {
                    await _Provider.ReleaseAsync(resolution, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException || ex is OperationCanceledException)
                {
                    // A lease that cannot be given back ends by itself.
                }
            }
        }

        /// <summary>
        /// After a restart: remove what killed runs left on disk, and watch again for the values of recent runs that the vault
        /// still holds. A value that a Harbor holds is watched for there, and a lease is not taken again to learn its value.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many values are watched again.</returns>
        public async Task<int> RestoreAsync(CancellationToken token = default)
        {
            _Builder.Sweep();
            if (_Provider == null) return 0;
            int restored = 0;
            DateTime now = DateTime.UtcNow;
            List<SecretUse> uses = await _Database.SecretUses.ListRecentAsync(now - DeliveredSecrets.KeptAfterRun, token).ConfigureAwait(false);
            foreach (SecretUse use in uses) if (await RestoreAsync(use, use.EndedUtc ?? now, token).ConfigureAwait(false)) restored++;
            return restored;
        }

        #endregion

        #region Private-Methods

        // Reads a value the Admiral holds. The redactor knows it before the caller does.
        private async Task<SecretResolution> ReadAsync(SecretRun run, SecretDelivery delivery, CancellationToken token)
        {
            if (_Provider == null || !_Provider.Handles(delivery.Reference))
                return SecretResolution.Unavailable(delivery.Reference, SecretResolutionStateEnum.WrongHost, "The Admiral cannot read " + delivery.Reference + ".");
            SecretResolution resolution = await _Provider.ResolveAsync(delivery.Reference, new SecretResolutionContext { TenantId = run.TenantId, RunId = run.RunId }, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null) return resolution;
            if (resolution.Value.Trim().Length < DeliveredSecretForms.MinLength)
                return SecretResolution.Unavailable(delivery.Reference, SecretResolutionStateEnum.Invalid, "The value has fewer than " + DeliveredSecretForms.MinLength + " characters, which cannot be removed from output safely.");
            DeliveredSecrets.Register(run.RunId, resolution.Value, delivery.Reference.SecretId);
            return resolution;
        }

        // Watches again for the value of an earlier use, as one that ended then, or null when its run goes on.
        private async Task<bool> RestoreAsync(SecretUse use, DateTime? endedUtc, CancellationToken token)
        {
            Secret? secret = await _Database.VaultSecrets.ReadAsync(use.TenantId, use.SecretId, token).ConfigureAwait(false);
            SecretReference? reference = secret?.ToReference();
            if (_Provider == null || reference == null || reference.Source == SecretSourceEnum.Leased || !_Provider.Handles(reference)) return false;
            SecretResolution resolution = await _Provider.ResolveAsync(reference, new SecretResolutionContext { TenantId = use.TenantId, RunId = use.RunId }, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null || resolution.Value.Trim().Length < DeliveredSecretForms.MinLength) return false;
            DeliveredSecrets.Register(use.RunId, resolution.Value, use.SecretId);
            if (endedUtc.HasValue) DeliveredSecrets.EndRun(use.RunId, endedUtc);
            return true;
        }

        #endregion
    }
}
