namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Runtimes;

    /// <summary>
    /// Decides what a mission's captain process is handed: its instructions, environment, MCP connection and token,
    /// permissions and runtime login, as one <see cref="AgentLaunchPlan"/>. Starting the process is
    /// <see cref="AgentLaunchPlanStarter"/>'s; tracking it is <see cref="AgentLifecycleHandler"/>'s. A new variable gets its
    /// own Add method, called from <see cref="PlanAsync"/>.
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AgentLaunchPlanner
    {
        #region Private-Members

        private readonly string _Header = "[AgentLaunchPlanner] ";
        private readonly AgentLifecycleHandler _Handler;
        private readonly IMessageTemplateService _Templates;
        private readonly IPromptTemplateService? _PromptTemplates;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="handler">The lifecycle handler whose settings and services this class shares.</param>
        /// <param name="templates">Message template service.</param>
        /// <param name="promptTemplates">Prompt template service, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when handler or templates is null.</exception>
        internal AgentLaunchPlanner(AgentLifecycleHandler handler, IMessageTemplateService templates, IPromptTemplateService? promptTemplates)
        {
            _Handler = handler ?? throw new ArgumentNullException(nameof(handler));
            _Templates = templates ?? throw new ArgumentNullException(nameof(templates));
            _PromptTemplates = promptTemplates;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Build the prompt: the mission's launch prompt, the commit guidance and, when the model profile asks for it, the
        /// output contract repeated at the end.
        /// </summary>
        /// <param name="captain">Captain being launched.</param>
        /// <param name="mission">Mission it runs.</param>
        /// <param name="vessel">The mission's vessel, or null.</param>
        /// <param name="dock">Dock it runs in.</param>
        /// <returns>The prompt.</returns>
        internal async Task<string> BuildInstructionsAsync(Captain captain, Mission mission, Vessel? vessel, Dock dock)
        {
            bool usesDock = mission.WorkspaceKind == WorkspaceKindEnum.Dock;
            Vessel launchVessel = vessel ?? (usesDock ? new Vessel
            {
                Name = "Unknown Vessel",
                DefaultBranch = dock.BranchName ?? mission.BranchName ?? "main"
            } : WorkspaceVessel.For(mission));
            string prompt = await MissionPromptBuilder.BuildLaunchPromptAsync(mission, launchVessel, captain, dock, _PromptTemplates, default,
                await new ImportedObjectiveText(_Handler.Database).ForMissionAsync(mission).ConfigureAwait(false)).ConfigureAwait(false);

            // Commit message guidance always applies; the Armada trailers are added only when commit metadata is on.
            Dictionary<string, string> templateContext = _Templates.BuildContext(mission, captain, null, null, dock);
            string commitInstructions = await _Templates.RenderCommitInstructionsAsync(_Handler.Settings.MessageTemplates, templateContext).ConfigureAwait(false);
            if (usesDock && !String.IsNullOrEmpty(commitInstructions))
                prompt += "\n\n" + commitInstructions;
            return MissionPromptBuilder.AppendContractReminder(prompt, DutyResolver.Of(mission), (await ReadLaunchProfileAsync(captain).ConfigureAwait(false))?.Rendering);
        }

        /// <summary>
        /// Plan a launch. Also writes the permission policy to the mission log, before the login is resolved, so a launch
        /// refused for its login still has the policy above the refusal.
        /// </summary>
        /// <param name="launch">The launch.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when launch is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">Thrown when the captain's login cannot be used.</exception>
        /// <exception cref="ModelWindowTooSmallException">Thrown when the mission does not fit in the model's context window.</exception>
        internal async Task<AgentLaunchPlan> PlanAsync(AgentLaunchContext launch)
        {
            if (launch == null) throw new ArgumentNullException(nameof(launch));
            Captain captain = launch.Captain;
            Mission mission = launch.Mission;
            RemoteAgentRuntime? remote = launch.Runtime as RemoteAgentRuntime;

            await new ModelWindowReader(_Handler.Database, _Handler.Logging).RequireFitAsync(launch, _Handler.Settings.LogDirectory, CancellationToken.None).ConfigureAwait(false);
            AgentLaunchMcp mcp = await PlanMcpAsync(launch).ConfigureAwait(false);
            Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Handler.Database.Voyages.ReadAsync(mission.VoyageId).ConfigureAwait(false);
            AgentLaunchPermission permission = await PlanPermissionAsync(launch, mcp.SessionToken != null, approvalVoyage?.ApprovalOptions).ConfigureAwait(false);

            // A shadow run launches as a consult does: the command policy Refuse and the harness's own read-only mode.
            bool shadow = ShadowRuns.IsShadow(approvalVoyage);
            if (shadow)
            {
                permission = new AgentLaunchPermission { Policy = CliPermissionPolicyEnum.Refuse, PromptTimeoutSeconds = permission.PromptTimeoutSeconds };
                WriteMissionLogNote(launch.LogFilePath, "shadow run: command policy Refuse, harness read only");
            }
            if (launch.Publish)
            {
                if (mcp.SessionToken == null || permission.InProcessPrompt == null) throw new Armada.Core.Services.Releases.ReleaseBlockedException(ReleaseConditionEnum.CommandPolicy, "The captain cannot be held to the release commands, because it got no run token or Armada answers no prompts.");
                permission = new AgentLaunchPermission { Policy = CliPermissionPolicyEnum.ApproveInArmada, PromptTimeoutSeconds = permission.PromptTimeoutSeconds, InProcessPrompt = permission.InProcessPrompt };
                WriteMissionLogNote(launch.LogFilePath, "publish stage: only the release commands run, whatever the rules say");
            }

            ToolServerLaunchSet toolServers = launch.Publish ? new ToolServerLaunchSet() : await PlanToolServersAsync(launch, remote, shadow).ConfigureAwait(false);
            string toolSection = ToolServerLaunchPlanner.PromptSection(toolServers.Entries);
            HarborLaunchDisplay? display = remote == null ? null : await BuildDisplayAsync(launch).ConfigureAwait(false);
            Employee? executive = display == null ? null : await HarborLaunchOrigin.ExecutiveAsync(_Handler.Database, mission.LineageId, _Handler.Logging).ConfigureAwait(false);
            if (display != null)
            {
                display.ExecutiveName = executive?.Name;
                await HarborLaunchOrigin.DescribeEmployeeAsync(_Handler.Database, display, mission.EmployeeId, executive, _Handler.Logging).ConfigureAwait(false);
            }

            // AG-6.11: what this run reads from outside is recorded; a tool server's output never passes through Armada.
            await UntrustedInputRecorder.RecordAsync(_Handler.Database, _Handler.Logging, mission, "prompt", UntrustedInputRecorder.SourcesOf(launch.Instructions)).ConfigureAwait(false);
            await UntrustedInputRecorder.RecordAsync(_Handler.Database, _Handler.Logging, mission, "tool_servers", toolServers.Entries.Select(e => e.Name).ToList()).ConfigureAwait(false);

            AgentLaunchEnvironment environment = new AgentLaunchEnvironment();
            if (remote == null) AddMcpConnection(environment, mcp);
            AddCompletionLine(environment, mission);
            string? traceParent = HeldSpans.Find(mission.Id)?.Id ?? LineageTrace.TraceParentOf(mission.LineageId);
            if (traceParent != null) environment.Add(LineageTrace.TraceParentVariable, traceParent, "join the trace of this work");
            if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
            {
                AddToolScope(environment, mission);
                await AddFirstResponseTimeoutAsync(environment, mission, captain).ConfigureAwait(false);
                AddSubmitTool(environment, mission);
            }

            return new AgentLaunchPlan
            {
                MissionId = mission.Id,
                EmployeeId = mission.EmployeeId,
                RevisionId = mission.RevisionId,
                LineageId = mission.LineageId,
                ExecutiveId = executive?.Id,
                Captain = CaptainRuntimeOptions.WithEffectiveAutoApprove(captain, permission.Policy == CliPermissionPolicyEnum.Bypass),
                HarborId = remote?.HarborId,
                WorkingDirectory = launch.Dock.WorktreePath,
                Model = captain.Model,
                Instructions = toolSection.Length == 0 ? launch.Instructions : launch.Instructions + "\n\n" + toolSection,
                ToolServers = toolServers.Entries,
                Environment = environment,
                Mcp = mcp,
                Permission = permission,
                Login = await _Handler.RuntimeFactory.LoginResolver.ResolveAsync(captain, CancellationToken.None).ConfigureAwait(false),
                LogFilePath = launch.LogFilePath,
                FinalMessageFilePath = launch.FinalMessageFilePath,
                Display = display,
                ReadOnly = shadow,
                AskEveryTool = launch.Publish
            };
        }

        #endregion

        #region Private-Methods

        private async Task<ToolServerLaunchSet> PlanToolServersAsync(AgentLaunchContext launch, RemoteAgentRuntime? remote, bool shadow)
        {
            Mission mission = launch.Mission;
            string host = remote?.HarborId ?? ToolServer.AdmiralHost;
            ToolServerLaunchSet set = await ToolServerLaunchPlanner.PlanAsync(_Handler.Database, mission.TenantId, mission.EmployeeId, host, launch.Captain.Runtime, shadow, launch.Secrets?.Material.Delivered).ConfigureAwait(false);
            if (launch.Secrets != null) ToolServerLaunchPlanner.Fill(set, launch.Secrets.Material.ToolServers);
            if (remote != null && set.Entries.Count > 0 && _Handler.HarborConnections?.Supports(remote.HarborId, HarborCapabilityFlags.ToolServers) != true)
                ToolServerLaunchPlanner.Withdraw(set, "Harbor " + remote.HarborId + " cannot be given tool servers. Update it");
            if (set.Entries.Count > 0) WriteMissionLogNote(launch.LogFilePath, "tool servers: " + String.Join(", ", set.Entries.Select(e => e.Name + " (" + e.EffectClass + ")")));
            foreach (ToolServerLaunchSkip skip in set.Skipped)
                WriteMissionLogNote(launch.LogFilePath, "tool server " + skip.Name + " left out: " + skip.Message);
            return set;
        }

        private async Task<AgentLaunchMcp> PlanMcpAsync(AgentLaunchContext launch)
        {
            MintedRunToken? minted = await _Handler.MintRunTokenAsync(launch.Captain, launch.Mission).ConfigureAwait(false);
            return new AgentLaunchMcp
            {
                Port = _Handler.Settings.McpPort,
                // The host the MCP listener is bound with.
                Host = ArmadaMcpConfigBuilder.ClientHostFor(_Handler.Settings.Rest.Hostname),
                SessionToken = minted?.Value,
                RunTokenId = minted?.Token.Id
            };
        }

        /// <summary>
        /// CLI tool permissions: the run's Approve all choice, then the employee's policy, then the captain's, then
        /// Permissions.MissionDefaultPolicy. A Deny rule for every tool turns Bypass into Refuse. Bypass maps to the runtime's bypass flag; ApproveInArmada routes Claude Code's and
        /// Mux's permission prompts to Armada (it needs the run token; a Harbor launch falls back unless that Harbor
        /// advertises the prompt capability for the runtime).
        /// </summary>
        private async Task<AgentLaunchPermission> PlanPermissionAsync(AgentLaunchContext launch, bool hasToken, RunApprovalOptions? approval)
        {
            Mission mission = launch.Mission;
            RemoteAgentRuntime? remote = launch.Runtime as RemoteAgentRuntime;
            bool harborCanPrompt = remote != null && _Handler.HarborConnections != null && _Handler.HarborConnections.CanPrompt(remote.HarborId, launch.Captain.Runtime);
            Employee? employee = await new StageEmployeeResolver(_Handler.Database).ReadForMissionAsync(mission).ConfigureAwait(false);
            List<CliPermissionRule> rules = await _Handler.Database.CliPermissionRules.EnumerateApplicableAsync(mission.TenantId, launch.Captain.Id, mission.VesselId, employee?.Id).ConfigureAwait(false);
            CliPermissionResolution resolution = CliPermissionPolicyResolver.ResolveForMission(_Handler.Settings, launch.Captain, employee, hasToken, remote != null, harborCanPrompt, approval, CliPermissionPolicyResolver.DeniesEveryTool(rules));

            Func<string, string, CancellationToken, Task<CliPermissionPromptOutcome>>? inProcessPrompt = null;
            CliPermissionService? permissions = _Handler.CliPermissions;
            if (permissions != null)
            {
                CliPermissionPromptContext promptContext = new CliPermissionPromptContext
                {
                    TenantId = mission.TenantId,
                    UserId = mission.UserId,
                    CaptainId = launch.Captain.Id,
                    Runtime = launch.Captain.Runtime,
                    MissionId = mission.Id,
                    VoyageId = mission.VoyageId,
                    VesselId = mission.VesselId,
                    WorkingDirectory = launch.Dock.WorktreePath,
                    EmployeeId = employee?.Id,
                    ExecutiveId = await CliPermissionOrganization.ExecutiveOfAsync(_Handler.Database, mission.LineageId).ConfigureAwait(false)
                };
                inProcessPrompt = (tool, input, cancel) => permissions.PromptAsync(promptContext, tool, input, cancel);
            }

            WriteMissionLogNote(launch.LogFilePath, resolution.Note);
            _Handler.Logging.Info(_Header + "mission " + mission.Id + " " + resolution.Note);

            return new AgentLaunchPermission
            {
                Policy = resolution.Effective,
                PromptTimeoutSeconds = approval?.TimeoutSeconds ?? _Handler.Settings.Permissions.PromptParkSeconds,
                InProcessPrompt = inProcessPrompt
            };
        }

        /// <summary>
        /// The Armada MCP URL and token, for tools the captain runs on the Admiral host. A Harbor adds its own from the URL it
        /// was given in the handshake.
        /// </summary>
        private static void AddMcpConnection(AgentLaunchEnvironment environment, AgentLaunchMcp mcp)
        {
            if (mcp.SessionToken == null) return;
            environment.Add("ARMADA_MCP_URL", ArmadaMcpConfigBuilder.GetMcpUrl(mcp.Port, mcp.Host), "reach Armada's tools");
            environment.Add(CaptainThreadMcpPlanner.TokenEnvironmentVariable, mcp.SessionToken, "act as the mission's employee");
        }

        /// <summary>
        /// Whether this duty must end with the completion line (the API endpoint runtime reads it; a Harbor receives it in
        /// the launch environment).
        /// </summary>
        private static void AddCompletionLine(AgentLaunchEnvironment environment, Mission mission)
        {
            if (!CompletionLine.IsRequiredFor(DutyResolver.Of(mission))) return;
            environment.Add(CompletionLine.RequiredEnvironmentVariable, "1", "this stage ends with the completion line");
        }

        /// <summary>
        /// The Armada MCP tools this duty is shown up front (the API endpoint runtime defers the rest of the catalog behind
        /// discovery). Exposure only: the run token still decides what may be called. CLI runtimes load MCP schemas on
        /// their own and are not given a scope.
        /// </summary>
        private static void AddToolScope(AgentLaunchEnvironment environment, Mission mission)
        {
            environment.Add(DutyToolScope.EnvironmentVariable, DutyToolScope.Format(DutyToolScope.ForMission(mission)), "tools shown up front");
        }

        /// <summary>
        /// The resolved first-response timeout (stage, employee, captain, endpoint, server; R17-4.3). Nothing set anywhere adds
        /// nothing, as in 1.6.0.
        /// </summary>
        private async Task AddFirstResponseTimeoutAsync(AgentLaunchEnvironment environment, Mission mission, Captain captain)
        {
            StageTimeSettings stageTime = await new StageTimeLookup(_Handler.Database, _Handler.Settings, _Handler.Logging).ResolveAsync(mission, captain).ConfigureAwait(false);
            if (!stageTime.FirstResponseTimeoutMs.HasValue) return;
            environment.Add(StageTimeLookup.FirstResponseTimeoutEnvironmentVariable,
                stageTime.FirstResponseTimeoutMs.Value.ToString(CultureInfo.InvariantCulture), "how long the model may take to start answering");
            _Handler.Logging.Debug(_Header + "mission " + mission.Id + " stage time: " + stageTime);
        }

        /// <summary>
        /// The submit tool this stage calls (RS-6.3), so the API endpoint runtime offers it natively. CLI runtimes see the MCP
        /// submit tools directly.
        /// </summary>
        private static void AddSubmitTool(AgentLaunchEnvironment environment, Mission mission)
        {
            string? submitTool = StageSubmissionTools.ToolForDuty(DutyResolver.OfOrBuild(mission));
            if (submitTool == null) return;
            environment.Add(StageSubmissionTools.ToolEnvironmentVariable, submitTool, "how this stage reports its result");
            environment.Add(StageSubmissionTools.DutyEnvironmentVariable,
                DutyResolver.OfOrBuild(mission).ToString(), "the contract the result is checked against");
        }

        /// <summary>
        /// The display fields a Harbor shows for a mission launch: the mission, vessel, voyage and position, captain, stage,
        /// and branch. A lookup that fails leaves its fields out; it never stops the launch.
        /// </summary>
        private async Task<HarborLaunchDisplay> BuildDisplayAsync(AgentLaunchContext launch)
        {
            Mission mission = launch.Mission;
            Voyage? voyage = null;
            List<MissionSummary>? voyageMissions = null;
            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                try
                {
                    voyage = await _Handler.Database.Voyages.ReadAsync(mission.VoyageId!).ConfigureAwait(false);
                    voyageMissions = await _Handler.Database.Missions.EnumerateSummariesByVoyageAsync(mission.VoyageId!).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Handler.Logging.Debug(_Header + "could not read voyage " + mission.VoyageId + " for the launch display of mission " + mission.Id + ": " + ex.Message);
                }
            }

            return HarborLaunchDisplayBuilder.ForMission(mission, launch.Captain, launch.Vessel, voyage, voyageMissions, launch.Dock.BranchName);
        }

        private async Task<ModelProfile?> ReadLaunchProfileAsync(Captain captain)
        {
            // Best effort: the launch prompt renders without the profile's rendering overrides when it cannot be read.
            if (String.IsNullOrEmpty(captain.ModelProfileId)) return null;
            try
            {
                return await _Handler.Database.ModelProfiles.ReadAsync(captain.ModelProfileId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Handler.Logging.Debug(_Header + "could not read model profile " + captain.ModelProfileId + " for the launch prompt: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Append an Armada note (for example the CLI tool permission policy and where to change it) to a mission log
        /// before the captain starts, so a refused tool in the log has its explanation above it.
        /// </summary>
        internal void WriteMissionLogNote(string logFilePath, string note)
        {
            if (String.IsNullOrEmpty(logFilePath) || String.IsNullOrEmpty(note)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
                File.AppendAllText(logFilePath, "[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "] " + CliPermissionPolicyResolver.MissionLogNoteLabel + note + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _Handler.Logging.Debug(_Header + "could not write the mission log note: " + ex.Message);
            }
        }

        #endregion
    }
}
