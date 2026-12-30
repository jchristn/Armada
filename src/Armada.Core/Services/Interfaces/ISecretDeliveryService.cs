namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Carries a delivery plan out (AG-8.5): reads the values on the host that has them, registers each with the redactor, hands them to one process and records the use.
    /// </summary>
    public interface ISecretDeliveryService
    {
        /// <summary>
        /// Read the values of a plan that this host resolves, register them with the redactor and lay them out for one process.
        /// Dispose the result when the process ends: it removes the files and gives leases back.
        /// </summary>
        /// <param name="plan">The plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the process is handed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when plan is null.</exception>
        Task<Armada.Core.Services.Secrets.SecretRunMaterial> PrepareAsync(SecretDeliveryPlan plan, CancellationToken token = default);

        /// <summary>
        /// Record that a run was handed the deliveries of a plan.
        /// </summary>
        /// <param name="plan">The plan.</param>
        /// <param name="deliveries">What was handed over.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The records.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        Task<List<SecretUse>> RecordAsync(SecretDeliveryPlan plan, IReadOnlyList<SecretDelivery> deliveries, CancellationToken token = default);

        /// <summary>
        /// Say that a run ended: its uses are closed and its values are watched for a while longer.
        /// </summary>
        /// <param name="runId">The mission, the check run or the conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task EndRunAsync(string runId, CancellationToken token = default);

        /// <summary>
        /// Read the value of a brokered delivery for an Armada tool that uses it for the run, register it with the redactor and
        /// record the use. The value is never returned to the run.
        /// </summary>
        /// <param name="plan">The plan, made for the run now.</param>
        /// <param name="grantId">The grant, one of <see cref="SecretDeliveryPlan.Brokered"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolution, whose value the tool uses and forgets.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the plan brokers no such grant.</exception>
        Task<SecretResolution> BrokerAsync(SecretDeliveryPlan plan, string grantId, CancellationToken token = default);

        /// <summary>
        /// Read a value that the Admiral holds for a run that asked for it, register it with the redactor and record the use. A
        /// lease is taken once for the run and given back when the run ends.
        /// </summary>
        /// <param name="plan">The plan of <see cref="ISecretDeliveryPlanner.PlanSecretAsync"/>, made for the run now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolution, whose value goes to the run and nowhere else.</returns>
        /// <exception cref="ArgumentNullException">Thrown when plan is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the plan allows no value that the Admiral holds.</exception>
        Task<SecretResolution> FetchAsync(SecretDeliveryPlan plan, CancellationToken token = default);

        /// <summary>
        /// Watch again for the values a run received before. The session of a conversation goes on in a later turn and can still
        /// repeat them.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="runId">The conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many values are watched again.</returns>
        Task<int> WatchAgainAsync(string tenantId, string runId, CancellationToken token = default);
    }
}
