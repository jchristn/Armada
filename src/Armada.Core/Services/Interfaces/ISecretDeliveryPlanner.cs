namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Decides which granted secrets a process is handed (AG-8.5). It is the one place that does, as RuntimeLoginEnvironmentPlanner is for logins. It reads grants and returns names, never values.
    /// </summary>
    public interface ISecretDeliveryPlanner
    {
        /// <summary>
        /// What a run is handed, and what it is not and why.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when run is null.</exception>
        Task<SecretDeliveryPlan> PlanAsync(SecretRun run, CancellationToken token = default);

        /// <summary>
        /// Whether a run may have one secret now. The first grant that allows it is the only delivery; else every grant of the
        /// secret is withheld with its reason. A run without a grant of it gets an empty plan.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="secretId">The secret (sec_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        Task<SecretDeliveryPlan> PlanSecretAsync(SecretRun run, string secretId, CancellationToken token = default);

        /// <summary>
        /// The host a run has to be placed on because of the secrets it would receive, whatever its <see cref="SecretRun.HarborId"/> says.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The requirement.</returns>
        /// <exception cref="ArgumentNullException">Thrown when run is null.</exception>
        Task<SecretHostRequirement> PlaceAsync(SecretRun run, CancellationToken token = default);
    }
}
