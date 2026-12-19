namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Gives a check the secrets that its workflow profile declares and a grant allows (AG-8.6). Thread safe.
    /// </summary>
    public sealed class CheckRunSecrets
    {
        #region Private-Members

        private readonly ISecretDeliveryPlanner _Planner;
        private readonly ISecretDeliveryService _Delivery;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="planner">Decides.</param>
        /// <param name="delivery">Reads and records.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public CheckRunSecrets(ISecretDeliveryPlanner planner, ISecretDeliveryService delivery)
        {
            _Planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _Delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The references that a profile's check declares. An input of another environment is left out.
        /// </summary>
        /// <param name="profile">Profile, or null.</param>
        /// <param name="environmentName">Environment the check runs for, or null.</param>
        /// <returns>References.</returns>
        public static List<SecretReference> Declared(WorkflowProfile? profile, string? environmentName)
        {
            List<SecretReference> declared = new List<SecretReference>();
            foreach (WorkflowInputReference input in profile?.RequiredInputs ?? new List<WorkflowInputReference>())
            {
                if (!String.IsNullOrWhiteSpace(input.EnvironmentName) && !String.Equals(input.EnvironmentName, environmentName, StringComparison.OrdinalIgnoreCase)) continue;
                SecretReference? reference = SecretReference.FromWorkflowInput(input);
                if (reference != null) declared.Add(reference);
            }

            return declared;
        }

        /// <summary>
        /// Read what a check receives and record it as used. The caller disposes the material when the command has ended and then
        /// calls <see cref="EndAsync"/>.
        /// </summary>
        /// <param name="run">The check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The material, or null when the check receives nothing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when run is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when a secret that the check is granted cannot be read.</exception>
        public async Task<SecretRunMaterial?> PrepareAsync(SecretRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            if (run.Declared.Count == 0) return null;
            SecretDeliveryPlan plan = await _Planner.PlanAsync(run, token).ConfigureAwait(false);
            if (plan.Deliveries.Count == 0) return null;
            SecretRunMaterial material = await _Delivery.PrepareAsync(plan, token).ConfigureAwait(false);
            try
            {
                // A check that would fail for want of its key says so, instead of a command that fails without one.
                if (material.Failed.Count > 0)
                    throw new InvalidOperationException("The check did not run: " + String.Join(" ", material.Failed.Select(f => "The secret " + f.SecretName + " could not be read. " + f.Message)));
                await _Delivery.RecordAsync(plan, material.Delivered, token).ConfigureAwait(false);
                return material;
            }
            catch
            {
                await material.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Say that a check ended.
        /// </summary>
        /// <param name="runId">The id it was planned with.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public Task EndAsync(string runId, CancellationToken token = default)
        {
            return _Delivery.EndRunAsync(runId, token);
        }

        #endregion
    }
}
