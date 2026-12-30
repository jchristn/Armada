namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Plans and hands over one secret whose use cannot be recorded once the process runs.
    /// </summary>
    internal sealed class UnrecordableSecretDelivery : ISecretDeliveryPlanner, ISecretDeliveryService
    {
        /// <summary>The files of the run were removed.</summary>
        internal bool Released { get; private set; } = false;

        /// <summary>The runs whose uses were closed.</summary>
        internal List<string> Ended { get; } = new List<string>();

        /// <inheritdoc />
        public Task<SecretDeliveryPlan> PlanAsync(SecretRun run, CancellationToken token = default)
        {
            SecretDeliveryPlan plan = new SecretDeliveryPlan { Run = run };
            plan.Deliveries.Add(new SecretDelivery { GrantId = "sgr_test", SecretName = "deploy key", VariableName = "DEPLOY_KEY" });
            return Task.FromResult(plan);
        }

        /// <inheritdoc />
        public Task<SecretDeliveryPlan> PlanSecretAsync(SecretRun run, string secretId, CancellationToken token = default)
        {
            return PlanAsync(run, token);
        }

        /// <inheritdoc />
        public Task<SecretHostRequirement> PlaceAsync(SecretRun run, CancellationToken token = default)
        {
            return Task.FromResult(new SecretHostRequirement());
        }

        /// <inheritdoc />
        public Task<SecretRunMaterial> PrepareAsync(SecretDeliveryPlan plan, CancellationToken token = default)
        {
            return Task.FromResult(new SecretRunMaterial(new Dictionary<string, string>(), new List<ToolServerSecret>(), plan.Deliveries, new List<SecretWithheld>(), null, () =>
            {
                Released = true;
                return Task.CompletedTask;
            }));
        }

        /// <inheritdoc />
        public Task<List<SecretUse>> RecordAsync(SecretDeliveryPlan plan, IReadOnlyList<SecretDelivery> deliveries, CancellationToken token = default)
        {
            throw new InvalidOperationException("the database is locked");
        }

        /// <inheritdoc />
        public Task EndRunAsync(string runId, CancellationToken token = default)
        {
            Ended.Add(runId);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<SecretResolution> BrokerAsync(SecretDeliveryPlan plan, string grantId, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<SecretResolution> FetchAsync(SecretDeliveryPlan plan, CancellationToken token = default)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task<int> WatchAgainAsync(string tenantId, string runId, CancellationToken token = default)
        {
            return Task.FromResult(0);
        }
    }
}
