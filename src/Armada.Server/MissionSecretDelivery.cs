namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Hands a mission's process the secrets its employee is granted (AG-8.5), and says which host such a mission must run on
    /// (AG-8.8). Only missions come here: a turn asks for each secret itself (<see cref="TurnSecretDelivery"/>). Thread safe.
    /// </summary>
    public sealed class MissionSecretDelivery
    {
        #region Private-Members

        private readonly string _Header = "[MissionSecretDelivery] ";
        private readonly DatabaseDriver _Database;
        private readonly ISecretDeliveryPlanner _Planner;
        private readonly ISecretDeliveryService _Delivery;
        private readonly LoggingModule _Logging;
        private readonly IReleaseSecretGate? _Release;
        private readonly HarborConnectionManager? _Harbors;
        private readonly SecretRunHosts? _Hosts;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="planner">Decides.</param>
        /// <param name="delivery">Reads and records.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="release">Names the registry a mission publishes to, or null when there is no release pipeline.</param>
        /// <param name="harbors">Connected Harbors, or null.</param>
        /// <param name="hosts">Told where each mission runs, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public MissionSecretDelivery(DatabaseDriver database, ISecretDeliveryPlanner planner, ISecretDeliveryService delivery, LoggingModule logging, IReleaseSecretGate? release = null, HarborConnectionManager? harbors = null, SecretRunHosts? hosts = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _Delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Release = release;
            _Harbors = harbors;
            _Hosts = hosts;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Where a mission must run because of a secret it receives.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The requirement. Its Harbor is null when any host will do.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<SecretHostRequirement> PlaceAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            string? release = _Release == null ? null : await _Release.ReadHostAsync(mission, token).ConfigureAwait(false);
            if (release != null) return new SecretHostRequirement { HarborId = release, Reason = "its release runs on Harbor " + release + " only" };
            if (String.IsNullOrEmpty(mission.EmployeeId)) return new SecretHostRequirement();
            return await _Planner.PlaceAsync(await SecretRunReader.ReadAsync(_Database, _Release, mission, null, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read what a mission's process receives on the host it was placed on. Nothing is handed over yet.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="runtime">The runtime that will start it.</param>
        /// <param name="kind">Which harness that is.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The launch, or null when the mission's employee has no grant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<MissionSecretLaunch?> PrepareAsync(Mission mission, IAgentRuntime runtime, AgentRuntimeEnum kind, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(runtime);
            if (String.IsNullOrEmpty(mission.EmployeeId)) return null;
            string? harborId = (runtime as RemoteAgentRuntime)?.HarborId;
            // Also without a grant: one can be made while the mission runs, and its employee then fetches the secret.
            Observe(runtime, mission.Id);
            SecretRun run = await SecretRunReader.ReadAsync(_Database, _Release, mission, harborId, token).ConfigureAwait(false);
            SecretDeliveryPlan plan = await _Planner.PlanAsync(run, token).ConfigureAwait(false);
            if (plan.Deliveries.Count == 0 && plan.Withheld.Count == 0) return null;

            string? cannot = harborId != null
                ? (_Harbors != null && _Harbors.Supports(harborId, HarborCapabilityFlags.SecretDelivery) ? null : "Harbor " + harborId + " cannot be given secrets. Update it.")
                : (runtime is ISecretReceiver ? null : runtime.Name + " cannot be given secrets.");
            if (cannot != null) Withhold(plan, plan.Deliveries.ToList(), cannot);
            await DropToolServersAsync(plan, run, kind, token).ConfigureAwait(false);
            return new MissionSecretLaunch(plan, await _Delivery.PrepareAsync(plan, token).ConfigureAwait(false), _Delivery, _Logging);
        }

        /// <summary>
        /// Follow a run that is about to start, or that was found again after a restart of the Admiral: where it is while it
        /// runs, and the end of its uses when it exits.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <param name="missionId">Mission.</param>
        /// <exception cref="ArgumentNullException">Thrown when runtime is null.</exception>
        public void Observe(IAgentRuntime runtime, string missionId)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            IDisposable? place = _Hosts?.Place(missionId, (runtime as RemoteAgentRuntime)?.HarborId);
            runtime.OnProcessExited += (processId, exitCode) =>
            {
                place?.Dispose();
                _ = EndAsync(missionId);
            };
        }

        #endregion

        #region Private-Methods

        private async Task EndAsync(string missionId)
        {
            try
            {
                await _Delivery.EndRunAsync(missionId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not close the secret uses of mission " + missionId + ": " + ex.Message);
            }
        }

        // A tool server that is not started gets no value, and nothing is recorded as used.
        private async Task DropToolServersAsync(SecretDeliveryPlan plan, SecretRun run, AgentRuntimeEnum kind, CancellationToken token)
        {
            List<SecretDelivery> forServers = plan.Deliveries.Where(d => d.ToolServerId != null).ToList();
            if (forServers.Count == 0) return;
            if (run.HarborId != null && _Harbors?.Supports(run.HarborId, HarborCapabilityFlags.ToolServers) != true)
            {
                Withhold(plan, forServers, "Harbor " + run.HarborId + " cannot be given tool servers. Update it.");
                return;
            }

            ToolServerLaunchSet set = await ToolServerLaunchPlanner.PlanAsync(_Database, run.TenantId, run.EmployeeId, run.HarborId ?? ToolServer.AdmiralHost, kind, run.Shadow, forServers, token).ConfigureAwait(false);
            foreach (IGrouping<string, SecretDelivery> server in forServers.GroupBy(d => d.ToolServerId!, StringComparer.Ordinal))
            {
                if (set.Entries.Any(e => e.ToolServerId == server.Key)) continue;
                Withhold(plan, server.ToList(), set.Skipped.FirstOrDefault(s => s.ToolServerId == server.Key)?.Message ?? "The tool server is not started for this run.");
            }
        }

        private static void Withhold(SecretDeliveryPlan plan, List<SecretDelivery> deliveries, string message)
        {
            foreach (SecretDelivery delivery in deliveries)
            {
                plan.Deliveries.Remove(delivery);
                if (plan.Withheld.Any(w => w.GrantId == delivery.GrantId && w.Reason == SecretWithheldEnum.HostCannot)) continue;
                plan.Withheld.Add(new SecretWithheld { GrantId = delivery.GrantId, SecretId = delivery.Reference.SecretId ?? "", SecretName = delivery.SecretName, Reason = SecretWithheldEnum.HostCannot, Message = message });
            }
        }

        #endregion
    }
}
