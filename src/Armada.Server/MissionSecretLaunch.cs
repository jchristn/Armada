namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The secrets of one mission launch, from the plan to the end of the process. Disposing it before the process started gives
    /// everything back.
    /// </summary>
    public sealed class MissionSecretLaunch : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>
        /// What was decided.
        /// </summary>
        public SecretDeliveryPlan Plan { get; }

        /// <summary>
        /// What was read.
        /// </summary>
        public SecretRunMaterial Material { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[MissionSecretLaunch] ";
        private readonly ISecretDeliveryService _Delivery;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        internal MissionSecretLaunch(SecretDeliveryPlan plan, SecretRunMaterial material, ISecretDeliveryService delivery, LoggingModule logging)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            Material = material ?? throw new ArgumentNullException(nameof(material));
            _Delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What the mission log says about the secrets of the run, by name.
        /// </summary>
        /// <returns>Lines.</returns>
        public List<string> Describe()
        {
            List<string> lines = new List<string>();
            if (Material.Delivered.Count > 0)
                lines.Add("secrets: " + String.Join(", ", Material.Delivered.Select(d => d.SecretName + " as " + d.VariableName + (d.ToolServerId == null ? "" : " of tool server " + d.ToolServerId))));
            foreach (SecretWithheld withheld in Plan.Withheld.Concat(Material.Failed))
                lines.Add("secret " + withheld.SecretName + (withheld.Reason == SecretWithheldEnum.Brokered ? " stays with Armada: " : " not delivered: ") + withheld.Message);
            return lines;
        }

        /// <summary>
        /// What a person should hear of: a secret that the run was meant to have and does not get. A grant of another vessel, duty
        /// or registry is no such thing.
        /// </summary>
        /// <returns>The secrets.</returns>
        public List<SecretWithheld> Missing()
        {
            return Plan.Withheld.Where(w => w.Reason == SecretWithheldEnum.WrongHost || w.Reason == SecretWithheldEnum.HostCannot || w.Reason == SecretWithheldEnum.SecretExpired
                || w.Reason == SecretWithheldEnum.Unavailable || w.Reason == SecretWithheldEnum.ReleaseBlocked || w.Reason == SecretWithheldEnum.VariableTaken).Concat(Material.Failed).ToList();
        }

        /// <summary>
        /// Why a grant gave the run nothing.
        /// </summary>
        /// <param name="grantId">Grant.</param>
        /// <returns>The reason, or null when it is not known.</returns>
        public string? Reason(string grantId)
        {
            return Material.Failed.Concat(Plan.Withheld).FirstOrDefault(w => w.GrantId == grantId)?.Message;
        }

        /// <summary>
        /// Give the secrets to the runtime that is about to start, and follow the run to its end.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <exception cref="ArgumentNullException">Thrown when runtime is null.</exception>
        public void Attach(IAgentRuntime runtime)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            if (runtime is RemoteAgentRuntime remote)
            {
                remote.Secrets = Material.ForHarbor;
                remote.OnSecretsReported += report => _ = RecordReportAsync(report);
            }
            else if (runtime is ISecretReceiver receiver)
            {
                receiver.SecretMaterial = Material;
            }

            runtime.OnProcessExited += (processId, exitCode) => _ = EndAsync();
        }

        /// <summary>
        /// The process runs: record what it was handed. A Harbor says itself what it handed over.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task StartedAsync(CancellationToken token = default)
        {
            if (Plan.Run.HarborId != null || Material.Delivered.Count == 0) return;
            await _Delivery.RecordAsync(Plan, Material.Delivered, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await Material.DisposeAsync().ConfigureAwait(false);
            await EndAsync().ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task RecordReportAsync(HarborSecretReport report)
        {
            try
            {
                foreach (SecretWithheld failed in report.Failed) _Logging.Warn(_Header + "secret " + failed.SecretName + " was not delivered to run " + Plan.Run.RunId + ": " + failed.Message);
                List<SecretDelivery> delivered = Material.Delivered.Where(d => report.DeliveredGrantIds.Contains(d.GrantId, StringComparer.Ordinal)).ToList();
                if (delivered.Count > 0) await _Delivery.RecordAsync(Plan, delivered).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not record the secrets of run " + Plan.Run.RunId + ": " + ex.Message);
            }
        }

        private async Task EndAsync()
        {
            try
            {
                await Material.DisposeAsync().ConfigureAwait(false);
                await _Delivery.EndRunAsync(Plan.Run.RunId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not close the secret uses of run " + Plan.Run.RunId + ": " + ex.Message);
            }
        }

        #endregion
    }
}
