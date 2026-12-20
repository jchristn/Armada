namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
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
                    EmployeeId = run.EmployeeId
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
            if (_Provider == null || !_Provider.Handles(delivery.Reference))
                return SecretResolution.Unavailable(delivery.Reference, SecretResolutionStateEnum.WrongHost, "The Admiral cannot read " + delivery.Reference + ".");
            SecretResolution resolution = await _Provider.ResolveAsync(delivery.Reference, new SecretResolutionContext { TenantId = plan.Run.TenantId, RunId = plan.Run.RunId }, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null) return resolution;
            if (resolution.Value.Trim().Length < DeliveredSecretForms.MinLength)
                return SecretResolution.Unavailable(delivery.Reference, SecretResolutionStateEnum.Invalid, "The value has fewer than " + DeliveredSecretForms.MinLength + " characters.");
            DeliveredSecrets.Register(plan.Run.RunId, resolution.Value, delivery.Reference.SecretId);
            await RecordAsync(plan, new List<SecretDelivery> { delivery }, token).ConfigureAwait(false);
            return resolution;
        }

        /// <summary>
        /// Say that a run ended: its uses are closed and its values are watched for a day longer.
        /// </summary>
        /// <param name="runId">The mission or the check run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task EndRunAsync(string runId, CancellationToken token = default)
        {
            DateTime now = DateTime.UtcNow;
            await _Database.SecretUses.EndAsync(runId, now, token).ConfigureAwait(false);
            DeliveredSecrets.EndRun(runId, now);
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
            foreach (SecretUse use in uses)
            {
                Secret? secret = await _Database.VaultSecrets.ReadAsync(use.TenantId, use.SecretId, token).ConfigureAwait(false);
                SecretReference? reference = secret?.ToReference();
                if (reference == null || reference.Source == SecretSourceEnum.Leased || !_Provider.Handles(reference)) continue;
                SecretResolution resolution = await _Provider.ResolveAsync(reference, new SecretResolutionContext { TenantId = use.TenantId, RunId = use.RunId }, token).ConfigureAwait(false);
                if (!resolution.IsAvailable || resolution.Value == null || resolution.Value.Trim().Length < DeliveredSecretForms.MinLength) continue;
                DeliveredSecrets.Register(use.RunId, resolution.Value, use.SecretId);
                DeliveredSecrets.EndRun(use.RunId, use.EndedUtc ?? now);
                restored++;
            }

            return restored;
        }

        #endregion
    }
}
