namespace Armada.Core.Services.Releases
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// The keys of registries over secret grants (AG-8.12). The delivery planner decides which grant applies, exactly as for any
    /// other run; this class asks it about one registry.
    /// </summary>
    public sealed class GrantedReleaseKeys : IReleaseKeys
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretDeliveryPlanner _Planner;
        private readonly ISecretDeliveryService _Deliveries;
        private readonly ISecretProvider _Provider;
        private readonly ContainmentService? _Containment;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="deliveries">Hands values over and records their use.</param>
        /// <param name="provider">Reads values on this host.</param>
        /// <param name="containment">What holds against a captain, or null.</param>
        public GrantedReleaseKeys(DatabaseDriver database, ISecretDeliveryService deliveries, ISecretProvider provider, ContainmentService? containment = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Deliveries = deliveries ?? throw new ArgumentNullException(nameof(deliveries));
            _Provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _Containment = containment;
            // The release conditions ask here about the grant, so this planner must not ask them back.
            _Planner = new SecretDeliveryPlanner(database, new ConditionsAskedElsewhere());
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<ReleaseKeyGrant> FindGrantAsync(ReleaseRun run, PackageRegistry registry, string employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            SecretDeliveryPlan plan = await PlanAsync(run, registry, employeeId, run.ReleaseId, token).ConfigureAwait(false);
            SecretDelivery? delivery = Find(plan, registry);
            if (delivery == null)
            {
                SecretWithheld? withheld = plan.Withheld.FirstOrDefault(w => w.SecretId == registry.SecretId);
                if (withheld?.Reason == SecretWithheldEnum.SecretExpired) return new ReleaseKeyGrant { KeyExpired = true, Problem = withheld.Message.TrimEnd('.') + ". Replace its value in the vault; its grants stay." };
                return new ReleaseKeyGrant { Problem = "The employee has no secret grant that reaches registry " + registry.Name + " for this vessel" + (withheld == null ? "" : ": " + withheld.Message.TrimEnd('.')) + ". A person grants it." };
            }

            SecretGrant? grant = await _Database.SecretGrants.ReadAsync(run.TenantId, delivery.GrantId, token).ConfigureAwait(false);
            if (grant == null || !grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry && s.Value == registry.Id))
                return new ReleaseKeyGrant { Problem = "The grant of " + delivery.SecretName + " does not name the registry " + registry.Name + ", so any run could receive the key. Grant it again for this registry." };
            bool brokered = registry.Brokered || delivery.Mode == SecretDeliveryModeEnum.Brokered;
            return new ReleaseKeyGrant
            {
                GrantId = grant.Id, SecretName = delivery.SecretName, Variable = brokered ? null : delivery.VariableName, FilePath = delivery.Mode == SecretDeliveryModeEnum.File, Brokered = brokered,
                KeyReach = grant.KeyReach ?? registry.KeyReach
            };
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(PackageRegistry registry, string runId, ReleaseRun? run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            if (run?.EmployeeId != null)
            {
                SecretDeliveryPlan plan = await PlanAsync(run, registry, run.EmployeeId, runId, token).ConfigureAwait(false);
                SecretDelivery? brokered = plan.Brokered.FirstOrDefault(d => d.Reference.SecretId == registry.SecretId);
                if (brokered != null) return await _Deliveries.BrokerAsync(plan, brokered.GrantId, token).ConfigureAwait(false);
            }

            Secret? secret = await _Database.VaultSecrets.ReadAsync(registry.TenantId, registry.SecretId ?? "", token).ConfigureAwait(false);
            SecretReference reference = secret?.ToReference() ?? new SecretReference { SecretId = registry.SecretId };
            if (secret == null) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "The secret of " + registry.Name + " is gone.");
            if (!_Provider.Handles(reference)) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.WrongHost, "The Admiral cannot read " + secret.Name + ".");
            SecretResolution resolution = await _Provider.ResolveAsync(reference, new SecretResolutionContext { TenantId = registry.TenantId, RunId = runId }, token).ConfigureAwait(false);
            if (resolution.IsAvailable && resolution.Value != null) DeliveredSecrets.Register(runId, resolution.Value, reference.SecretId);
            return resolution;
        }

        /// <inheritdoc />
        public async Task<SecretReference> ReferAsync(PackageRegistry registry, string harborId, string runId, ReleaseRun? run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            Secret? secret = await _Database.VaultSecrets.ReadAsync(registry.TenantId, registry.SecretId ?? "", token).ConfigureAwait(false);
            if (secret == null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The secret of " + registry.Name + " is gone.");
            if (secret.HarborId != harborId) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The key of " + registry.Name + " is not on the Harbor that this release runs on. Cancel the release and start it again.");
            if (run?.EmployeeId == null) return secret.ToReference();
            SecretDeliveryPlan plan = await PlanAsync(run, registry, run.EmployeeId, runId, token).ConfigureAwait(false);
            SecretDelivery? delivery = Find(plan, registry);
            if (delivery == null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryGrant, plan.Withheld.FirstOrDefault(w => w.SecretId == registry.SecretId)?.Message ?? "The employee has no secret grant that reaches " + registry.Name + ".");
            await _Deliveries.RecordAsync(plan, new[] { delivery }, token).ConfigureAwait(false);
            return secret.ToReference();
        }

        /// <inheritdoc />
        public async Task<string> ContainmentAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            if (_Containment == null) return "The containment of captains is not known.";
            ContainmentStatement statement = await _Containment.AssessAsync(run.TenantId, token).ConfigureAwait(false);
            return (statement.Protects + " " + statement.Reason).Trim();
        }

        #endregion

        #region Private-Methods

        private static SecretDelivery? Find(SecretDeliveryPlan plan, PackageRegistry registry)
        {
            return plan.Deliveries.Concat(plan.Brokered).FirstOrDefault(d => d.ToolServerId == null && d.Reference.SecretId == registry.SecretId);
        }

        private Task<SecretDeliveryPlan> PlanAsync(ReleaseRun run, PackageRegistry registry, string employeeId, string runId, CancellationToken token)
        {
            return _Planner.PlanAsync(new SecretRun
            {
                TenantId = run.TenantId, Kind = SecretRunKindEnum.Mission, RunId = runId, EmployeeId = employeeId, Duty = DutyEnum.Release, VesselId = run.VesselId, HarborId = run.HarborId, RegistryId = registry.Id
            }, token);
        }

        private sealed class ConditionsAskedElsewhere : IReleaseSecretGate
        {
            public Task<string?> ReadRegistryAsync(Mission mission, CancellationToken token = default)
            {
                return Task.FromResult<string?>(null);
            }

            public Task<string?> RefuseAsync(SecretRun run, SecretGrant grant, CancellationToken token = default)
            {
                return Task.FromResult<string?>(null);
            }
        }

        #endregion
    }
}
