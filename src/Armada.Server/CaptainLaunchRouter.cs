namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Decides where a captain launch runs: on a connected, eligible Harbor (over its link) or on the Admiral host. One
    /// routing policy for every launch -- missions (through <see cref="AgentLifecycleHandler"/>) and interactive launches
    /// (captain chat, conversation turns and narrations, reading docks, vessel context): dock
    /// affinity, the vessel's preferred Harbor and required capabilities, the requested runtime as a capability, least
    /// load, and requireHarborForLaunch (only the launching user's Harbors are eligible, and a launch with none is
    /// refused instead of running on the Admiral host). With the policy off and no eligible Harbor, the launch runs on
    /// the Admiral host as in Local mode.
    /// </summary>
    public class CaptainLaunchRouter
    {
        #region Private-Members

        private readonly string _Header = "[CaptainLaunchRouter] ";
        private readonly ArmadaSettings _Settings;
        private readonly AgentRuntimeFactory _RuntimeFactory;
        private readonly HarborConnectionManager? _Harbors;
        private readonly Func<string, ModelEndpoint?>? _EndpointResolver;
        private readonly LoggingModule _Logging;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, RemoteAgentRuntime> _ActiveRemote =
            new System.Collections.Concurrent.ConcurrentDictionary<int, RemoteAgentRuntime>();

        /// <summary>
        /// Lineages, so that a Harbor job a person started is shown in one, or null.
        /// </summary>
        public Armada.Core.Services.LineageContext? Lineages { get; set; } = null;

        private TimeSpan _HarborReconnectWait = TimeSpan.FromSeconds(30);
        private TimeSpan _RecentHarborWindow = TimeSpan.FromMinutes(5);

        #endregion

        #region Public-Members

        /// <summary>
        /// Longest time an interactive launch waits for a Harbor that was connected recently to reconnect. Zero never waits.
        /// Minimum zero; defaults to 30 seconds.
        /// </summary>
        public TimeSpan HarborReconnectWait
        {
            get => _HarborReconnectWait;
            set => _HarborReconnectWait = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        /// <summary>
        /// How recently a Harbor must have been connected for a launch to wait for it. Minimum zero; defaults to 5 minutes,
        /// which covers an Admiral restart.
        /// </summary>
        public TimeSpan RecentHarborWindow
        {
            get => _RecentHarborWindow;
            set => _RecentHarborWindow = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Admiral settings (requireHarborForLaunch).</param>
        /// <param name="runtimeFactory">Factory for runtimes that run on the Admiral host.</param>
        /// <param name="harbors">Harbor connection manager, or null when Harbor delegation is not wired.</param>
        /// <param name="endpointResolver">Resolves an API-endpoint captain's model endpoint for a Harbor launch, or null.</param>
        /// <param name="logging">Logging module.</param>
        public CaptainLaunchRouter(ArmadaSettings settings, AgentRuntimeFactory runtimeFactory, HarborConnectionManager? harbors, Func<string, ModelEndpoint?>? endpointResolver, LoggingModule logging)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _RuntimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
            _Harbors = harbors;
            _EndpointResolver = endpointResolver;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Decide where a launch runs without creating a runtime. Never throws for routing failures: a failure is a
        /// decision with no Harbor and its reason.
        /// </summary>
        /// <param name="context">Launch to route.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision.</returns>
        public async Task<CaptainLaunchDecision> DecideAsync(CaptainLaunchContext context, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            Armada.Core.Services.CaptainEligibility.RequireActive(context.Captain);

            CaptainLaunchDecision result = new CaptainLaunchDecision();
            result.HarborRequired = _Settings.RequireHarborForLaunch || _Settings.HostedMode ||
                (context.Captain.Runtime == AgentRuntimeEnum.ApiEndpoint && !String.IsNullOrWhiteSpace(context.Captain.ModelEndpointId)
                 && _EndpointResolver?.Invoke(context.Captain.ModelEndpointId)?.InferenceOptions.RequireHarbor == true);
            string? pinnedHarborId = PinnedHarborOf(context);
            bool loginPin = pinnedHarborId != null && String.IsNullOrWhiteSpace(context.PinnedHarborId);

            if (_Harbors == null)
            {
                result.Reason = "Harbor delegation is not available on this Admiral";
                return result;
            }

            if (!_Harbors.HasConnectedHarbor())
            {
                result.Reason = "no Harbor is connected";
                return result;
            }

            result.AnyHarborConnected = true;
            try
            {
                HarborRoutingRequest request = BuildRequest(context, result.HarborRequired);

                _Logging.Debug(_Header + "Harbor routing for " + context.Purpose + " (captain " + context.Captain.Id + "): tenant=" + (context.TenantId ?? "(none)")
                    + " runtime=" + request.RequestedRuntime + " dockHarbor=" + (request.ExistingHarborId ?? "(none)")
                    + " connected=[" + String.Join(",", _Harbors.ConnectedHarborIds) + "]");

                HarborRoutingDecision decision = await _Harbors.SelectHarborAsync(context.TenantId, request, token).ConfigureAwait(false);
                if (decision.Success && !String.IsNullOrWhiteSpace(decision.HarborId))
                {
                    result.HarborId = decision.HarborId;
                    result.Reason = loginPin ? "The captain's runtime login lives on this Harbor." : decision.Reason ?? "Selected an eligible Harbor.";
                    return result;
                }

                result.Reason = loginPin ? "Harbor " + pinnedHarborId + ", where the captain's runtime login lives, cannot take it now (it is not connected, is disabled or lacks the runtime)" : decision.Reason ?? "no eligible Harbor";
                result.CapableHarborsAtCapacity = decision.CapableHarborsAtCapacity;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.Reason = "Harbor routing failed: " + ex.Message;
                result.RoutingFailed = true;
                _Logging.Warn(_Header + "Harbor routing failed: " + ex.ToString());
            }

            return result;
        }

        /// <summary>
        /// Route an interactive (non-mission) launch and create the runtime to start. A captain routed to a Harbor gets a
        /// remote runtime that runs it there; otherwise a local runtime. API-endpoint interactive captains default to in-process execution on
        /// the Admiral; on a hosted Admiral, and for an endpoint with RequireHarbor, a launch uses the same remote selection and fail-closed routing.
        /// A launch that can only run on a Harbor waits up to <see cref="HarborReconnectWait"/> when all it lacks is the link of
        /// a Harbor that was connected recently.
        /// </summary>
        /// <param name="context">Launch to route.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The target to start.</returns>
        /// <exception cref="HarborLaunchUnavailableException">requireHarborForLaunch is on and no eligible Harbor is
        /// connected; the launch must not run on the Admiral host.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled, also while waiting for a Harbor.</exception>
        public async Task<CaptainLaunchTarget> SelectAsync(CaptainLaunchContext context, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            Armada.Core.Services.CaptainEligibility.RequireActive(context.Captain);

            // A hosted Admiral runs no customer work itself, so there the API-endpoint captain of an executive needs a Harbor too.
            if (!_Settings.HostedMode && context.Captain.Runtime == AgentRuntimeEnum.ApiEndpoint
                && (String.IsNullOrWhiteSpace(context.Captain.ModelEndpointId) || _EndpointResolver?.Invoke(context.Captain.ModelEndpointId)?.InferenceOptions.RequireHarbor != true))
                return new CaptainLaunchTarget(_RuntimeFactory.Create(context.Captain.Runtime), null, "API-endpoint captains run in-process on the Admiral");

            CaptainLaunchDecision decision = await DecideAsync(context, token).ConfigureAwait(false);
            HarborLaunchObstacle? obstacle = null;
            bool waited = false;
            Stopwatch waiting = Stopwatch.StartNew();

            // A pinned launch runs on its Harbor or not at all, whatever the policy, so it waits like a required one.
            while (decision.HarborId == null && (decision.HarborRequired || PinnedHarborOf(context) != null))
            {
                obstacle = await FindObstacleAsync(context, decision, token).ConfigureAwait(false);
                List<string> awaited = _Harbors == null ? new List<string>() : obstacle.Missing.Where(h => _Harbors.WasLinkedWithin(h, _RecentHarborWindow)).Select(h => h.Id).ToList();
                TimeSpan left = _HarborReconnectWait - waiting.Elapsed;
                if (_Harbors == null || awaited.Count == 0 || left <= TimeSpan.Zero) break;

                if (!waited) _Logging.Info(_Header + context.Purpose + " for captain " + context.Captain.Id + " waits up to " + (int)left.TotalSeconds + "s for Harbor " + String.Join(", ", awaited) + " to reconnect");
                waited = true;
                if (!await _Harbors.WaitForLinkAsync(awaited, left, token).ConfigureAwait(false)) break;
                decision = await DecideAsync(context, token).ConfigureAwait(false);
            }

            if (decision.HarborId != null && _Harbors != null)
            {
                _Logging.Info(_Header + "running " + context.Purpose + " for captain " + context.Captain.Id + " on Harbor " + decision.HarborId + " (" + decision.Reason + ")");
                RemoteAgentRuntime remote = new RemoteAgentRuntime(_Harbors, decision.HarborId, context.Captain.Runtime, _EndpointResolver);
                remote.UseScratchWorkingDirectory = context.AllowScratchWorkingDirectory;
                remote.JobKind = context.Kind;
                remote.MissionId = context.MissionId;
                remote.Display = context.Display;
                remote.LineageId = await LineageOfAsync(context, token).ConfigureAwait(false);
                remote.OnProcessStarted += processId => _ActiveRemote[processId] = remote;
                remote.OnProcessExited += (processId, exitCode) => _ActiveRemote.TryRemove(new KeyValuePair<int, RemoteAgentRuntime>(processId, remote));
                return new CaptainLaunchTarget(remote, decision.HarborId, decision.Reason) { WaitedForHarbor = waited };
            }

            if (decision.HarborRequired)
            {
                string message = (obstacle ?? HarborLaunchObstacle.Unknown(decision.Reason)).Describe(waited) + " Harbor execution is required, so the "
                    + context.Purpose + " will not run on the Admiral host.";
                _Logging.Warn(_Header + message + " (" + decision.Reason + ")");
                throw new HarborLaunchUnavailableException(context.PinnedHarborId, true, message) { WaitedForHarbor = waited };
            }

            _Logging.Debug(_Header + decision.Reason + "; running " + context.Purpose + " for captain " + context.Captain.Id + " on the Admiral host");
            return new CaptainLaunchTarget(_RuntimeFactory.Create(context.Captain.Runtime), null, decision.Reason) { WaitedForHarbor = waited };
        }

        /// <summary>
        /// Whether a connected Harbor can send a runtime's permission prompts to Armada (Approve in Armada).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="runtime">Captain runtime.</param>
        /// <returns>True when the Harbor advertised it for the runtime.</returns>
        public bool HarborCanPrompt(string? harborId, AgentRuntimeEnum runtime)
        {
            return _Harbors != null && !String.IsNullOrWhiteSpace(harborId) && _Harbors.CanPrompt(harborId!, runtime);
        }

        /// <summary>
        /// Whether a connected Harbor advertises a capability.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="flag">Name from <c>HarborCapabilityFlags</c>.</param>
        /// <returns>True when it does.</returns>
        public bool HarborSupports(string? harborId, string flag)
        {
            return _Harbors != null && !String.IsNullOrWhiteSpace(harborId) && _Harbors.Supports(harborId!, flag);
        }

        /// <summary>
        /// Whether a Harbor is linked to this Admiral right now.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when the Harbor is connected; false when it is not, or Harbor delegation is not wired.</returns>
        public bool IsHarborConnected(string? harborId)
        {
            return _Harbors != null && !String.IsNullOrWhiteSpace(harborId) && _Harbors.IsConnected(harborId!);
        }

        /// <summary>
        /// Whether a process id belongs to a captain this Admiral is running on a Harbor.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True when a Harbor job is tracked under that process id.</returns>
        public bool IsHarborProcess(int processId)
        {
            return _Harbors != null && _Harbors.TryGetHarborForProcess(processId, out string? harborId) && !String.IsNullOrWhiteSpace(harborId);
        }

        /// <summary>
        /// Stop a captain process: on its Harbor when the process id belongs to a Harbor job, otherwise on the Admiral
        /// host through the runtime's own stop.
        /// </summary>
        /// <param name="runtime">Captain runtime type.</param>
        /// <param name="processId">Process id.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task StopAsync(AgentRuntimeEnum runtime, int processId, CancellationToken token = default)
        {
            // A launch this router sent to a Harbor: stop it through its own runtime, which also reports the exit to
            // whoever is waiting for it.
            if (_ActiveRemote.TryGetValue(processId, out RemoteAgentRuntime? active))
            {
                await active.StopAsync(processId, token).ConfigureAwait(false);
                return;
            }

            if (_Harbors != null && _Harbors.TryGetHarborForProcess(processId, out string? harborId) && !String.IsNullOrWhiteSpace(harborId))
            {
                await _Harbors.KillByProcessIdAsync(processId, 10000, token).ConfigureAwait(false);
                return;
            }

            IAgentRuntime local = _RuntimeFactory.Create(runtime);
            await local.StopAsync(processId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Describe a launch failure a user can act on: no Harbor to run the captain (requireHarborForLaunch), the
        /// runtime's CLI missing on the Admiral host, or a Harbor that could not start the captain.
        /// </summary>
        /// <param name="failure">The failure.</param>
        /// <param name="message">User-facing message.</param>
        /// <param name="code">Machine-readable reason.</param>
        /// <returns>True when the failure is one of those; false for any other failure.</returns>
        public static bool TryDescribeFailure(Exception failure, out string message, out CaptainChatErrorCodeEnum code)
        {
            message = String.Empty;
            code = CaptainChatErrorCodeEnum.HarborLaunchFailed;
            if (failure == null) return false;

            if (failure is HarborLaunchUnavailableException unavailable)
            {
                message = unavailable.Message;
                code = CaptainChatErrorCodeEnum.HarborRequired;
                return true;
            }

            if (failure is AgentRuntimeNotInstalledException missing)
            {
                message = "The " + missing.Runtime + " CLI ('" + missing.Executable + "') is not installed on the Admiral host. "
                    + "Install it there, or connect a Harbor on a machine that has it (the captain then runs on that machine).";
                code = CaptainChatErrorCodeEnum.RuntimeNotInstalled;
                return true;
            }

            if (failure is HarborJobFailedException harborFailure)
            {
                message = harborFailure.Message;
                code = CaptainChatErrorCodeEnum.HarborLaunchFailed;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Rewrite a prompt that points the captain at a context file on the Admiral host ("Read `path` ...") for a
        /// captain on a Harbor, which cannot read that file: the reference is replaced and the file's content appended.
        /// </summary>
        /// <param name="prompt">Prompt that references the file.</param>
        /// <param name="promptFilePath">Context file on the Admiral host.</param>
        /// <returns>The prompt with the file inlined.</returns>
        public static string InlinePromptFile(string prompt, string promptFilePath)
        {
            if (String.IsNullOrEmpty(prompt) || String.IsNullOrEmpty(promptFilePath)) return prompt;
            string content = ReadPromptFile(promptFilePath);
            if (String.IsNullOrWhiteSpace(content)) return prompt;
            string rewritten = prompt.Replace("Read `" + promptFilePath + "`", "Read the session context at the end of this prompt", StringComparison.Ordinal);
            return rewritten + "\n\n## Session context\n\n" + content.Trim() + "\n";
        }

        /// <summary>
        /// Read a prompt file the Admiral wrote and return it inline. A captain on a Harbor cannot read files on the
        /// Admiral host, so a launch routed there gets the file's content in its prompt instead of its path.
        /// </summary>
        /// <param name="promptFilePath">Prompt file on the Admiral host.</param>
        /// <returns>The file content, or an empty string when it cannot be read.</returns>
        public static string ReadPromptFile(string promptFilePath)
        {
            if (String.IsNullOrEmpty(promptFilePath)) return String.Empty;
            try { return File.ReadAllText(promptFilePath); }
            catch (IOException) { return String.Empty; }
            catch (UnauthorizedAccessException) { return String.Empty; }
        }

        #endregion

        #region Private-Methods

        // A captain with a runtime login runs only where that login lives; on any other host the launch is refused. Asking for
        // that Harbor is also what keeps an executive's captains apart from its contributors' (docs/CONTAINMENT.md).
        private static string? PinnedHarborOf(CaptainLaunchContext context)
        {
            if (!String.IsNullOrWhiteSpace(context.PinnedHarborId)) return context.PinnedHarborId;
            return String.IsNullOrEmpty(context.Captain.LoginId) ? null : context.Captain.LaunchHarborId;
        }

        private HarborRoutingRequest BuildRequest(CaptainLaunchContext context, bool harborRequired)
        {
            HarborRoutingRequest request = new HarborRoutingRequest
            {
                ExistingHarborId = PinnedHarborOf(context),
                PreferredHarborId = context.Vessel?.PreferredHarborId,
                RequestedRuntime = context.Captain.Runtime.ToString(),
                RequiredCapabilities = SplitCapabilities(context.Vessel?.RequiredCapabilities),
                RestrictToOwner = harborRequired,
                OwnerUserId = context.UserId,
                ExcludedHarborIds = new List<string>(context.ExcludedHarborIds ?? new List<string>())
            };

            if (context.Captain.Runtime == AgentRuntimeEnum.ApiEndpoint && !String.IsNullOrWhiteSpace(context.Captain.ModelEndpointId))
            {
                InferenceOptions? inference = _EndpointResolver?.Invoke(context.Captain.ModelEndpointId)?.InferenceOptions;
                if (inference?.RequiresPolicySupport == true) request.RequiredCapabilities.Add(HarborProtocol.InferencePolicyCapability);
                if (inference?.RequiresContextSupport == true) request.RequiredCapabilities.Add(HarborProtocol.InferenceContextCapability);
                if (inference?.RequiresStreamingSupport == true) request.RequiredCapabilities.Add(HarborProtocol.InferenceStreamingCapability);
            }

            return request;
        }

        private async Task<HarborLaunchObstacle> FindObstacleAsync(CaptainLaunchContext context, CaptainLaunchDecision decision, CancellationToken token)
        {
            if (_Harbors == null || decision.RoutingFailed) return HarborLaunchObstacle.Unknown(decision.Reason);
            if (decision.CapableHarborsAtCapacity) return HarborLaunchObstacle.AtCapacity(decision.Reason);
            try
            {
                HarborRoutingRequest request = BuildRequest(context, decision.HarborRequired);
                List<Harbor> candidates = await _Harbors.ListCandidatesAsync(context.TenantId, request.RestrictToOwner, request.OwnerUserId, token).ConfigureAwait(false);
                return HarborLaunchObstacle.Find(candidates, _Harbors.IsConnected, request);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not read the Harbors of a refused launch: " + ex.ToString());
                return HarborLaunchObstacle.Unknown(decision.Reason);
            }
        }

        private static List<string> SplitCapabilities(string? capabilities)
        {
            List<string> result = new List<string>();
            if (String.IsNullOrWhiteSpace(capabilities)) return result;
            string[] parts = capabilities.Split(new char[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string trimmed = part.Trim();
                if (trimmed.Length > 0 && !result.Contains(trimmed)) result.Add(trimmed);
            }

            return result;
        }

        // A job a person started has no employee, so the lineage is the person's, one for each thing the job serves.
        private async Task<string?> LineageOfAsync(CaptainLaunchContext context, CancellationToken token)
        {
            if (context.LineageId != null || Lineages == null || String.IsNullOrEmpty(context.LineageRootReference)) return context.LineageId;
            try
            {
                LineageOpening opening = new LineageOpening { TenantId = context.TenantId, RootKind = context.LineageRootKind, RootReference = context.LineageRootReference };
                if (!String.IsNullOrEmpty(context.UserId)) opening.UserIds.Add(context.UserId);
                return (await Lineages.FindOrOpenAsync(opening, token).ConfigureAwait(false)).Id;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "no lineage for " + context.Purpose + ": " + ex.Message);
                return null;
            }
        }

        #endregion
    }
}
