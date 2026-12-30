namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Prepares a turn for secrets. A turn asks for a secret with get_secret when it needs one and starts with none, except for
    /// those that only its Harbor holds: these reach it in its environment, because the Admiral must not see them. Thread safe.
    /// </summary>
    public sealed class TurnSecretDelivery
    {
        #region Private-Members

        private readonly string _Header = "[TurnSecretDelivery] ";
        private readonly DatabaseDriver _Database;
        private readonly ISecretDeliveryPlanner _Planner;
        private readonly ISecretDeliveryService _Delivery;
        private readonly SecretRunHosts _Hosts;
        private readonly LoggingModule _Logging;
        private readonly HarborConnectionManager? _Harbors;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="planner">Decides.</param>
        /// <param name="delivery">Reads and records.</param>
        /// <param name="hosts">Where the runs under way are.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="harbors">Connected Harbors, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public TurnSecretDelivery(DatabaseDriver database, ISecretDeliveryPlanner planner, ISecretDeliveryService delivery, SecretRunHosts hosts, LoggingModule logging, HarborConnectionManager? harbors = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _Delivery = delivery ?? throw new ArgumentNullException(nameof(delivery));
            _Hosts = hosts ?? throw new ArgumentNullException(nameof(hosts));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Harbors = harbors;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Prepare a turn whose runtime was chosen and has not started.
        /// </summary>
        /// <param name="run">The turn's run token, or null for a chat with one captain.</param>
        /// <param name="runtime">The runtime that will start it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to dispose when the turn ended, or null when no employee works in it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when runtime is null.</exception>
        public async Task<IAsyncDisposable?> PrepareAsync(RunToken? run, IAgentRuntime runtime, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            if (String.IsNullOrEmpty(run?.TurnId) || String.IsNullOrEmpty(run.EmployeeId)) return null;
            Turn? turn = await _Database.Turns.ReadAsync(run.TurnId, token).ConfigureAwait(false);
            if (turn == null) return null;

            string? harborId = (runtime as RemoteAgentRuntime)?.HarborId;
            string runId = turn.ConversationId ?? turn.Id;
            TurnSecretLaunch launch = new TurnSecretLaunch(_Hosts.Place(turn.Id, harborId), runId, _Delivery, _Logging);
            try
            {
                // The harness session of the conversation can still hold what an earlier turn fetched.
                await _Delivery.WatchAgainAsync(turn.TenantId, runId, token).ConfigureAwait(false);
                if (harborId != null) launch.Held = await PrepareHeldAsync(turn, harborId, runtime, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "turn " + turn.Id + " starts without the secrets of its Harbor: " + ex.Message);
            }
            catch
            {
                await launch.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            return launch;
        }

        #endregion

        #region Private-Methods

        private async Task<MissionSecretLaunch?> PrepareHeldAsync(Turn turn, string harborId, IAgentRuntime runtime, CancellationToken token)
        {
            if (_Harbors == null || !_Harbors.Supports(harborId, HarborCapabilityFlags.SecretDelivery)) return null;
            SecretRun run = await SecretTurnReader.ReadAsync(_Database, turn, harborId, token).ConfigureAwait(false);
            if (!run.StartedByPerson) return null;
            SecretDeliveryPlan plan = await _Planner.PlanAsync(run, token).ConfigureAwait(false);
            plan.Deliveries.RemoveAll(d => d.FromAdmiral || d.ToolServerId != null);
            if (plan.Deliveries.Count == 0) return null;
            MissionSecretLaunch held = new MissionSecretLaunch(plan, await _Delivery.PrepareAsync(plan, token).ConfigureAwait(false), _Delivery, _Logging);
            held.Attach(runtime);
            return held;
        }

        #endregion
    }
}
