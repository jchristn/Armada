namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Runs the stages of remote employees (AG-4.13): a stage whose employee is remote is sent to its agent as a task instead
    /// of to a captain. The agent is sent the prior
    /// stage's handoff and the contract. Its data part, or the JSON object in its text, is checked against the duty's contract and stored as the stage's submission; a
    /// duty with no contract takes the agent's report. What came back is the stage's output, wrapped as untrusted content,
    /// and the stage then completes as any other does. An agent that cannot be reached is tried again while the
    /// RemoteUnavailable allowance lasts, and the stage fails after that.
    /// </summary>
    public sealed class RemoteStageRunner : IRemoteStageRunner
    {
        #region Public-Members

        /// <summary>
        /// Stops the work in flight when the Admiral stops.
        /// </summary>
        public CancellationToken Stopping { get; set; } = CancellationToken.None;

        /// <summary>
        /// Stages being sent now, by mission id.
        /// </summary>
        public int Running => _Running.Count;

        #endregion

        #region Private-Members

        private const string _Header = "[RemoteStageRunner] ";
        private readonly MissionService _Missions;
        private readonly DatabaseDriver _Database;
        private readonly RemoteWorkSender _Sender;
        private readonly RemoteConsultCheck _Consult;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, string> _Running = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="missions">Mission service.</param>
        /// <param name="database">Database.</param>
        /// <param name="sender">Sends the work.</param>
        /// <param name="consult">Decides ConsultOutside.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteStageRunner(MissionService missions, DatabaseDriver database, RemoteWorkSender sender, RemoteConsultCheck consult, ArmadaSettings settings, LoggingModule logging)
        {
            _Missions = missions ?? throw new ArgumentNullException(nameof(missions));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _Consult = consult ?? throw new ArgumentNullException(nameof(consult));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<bool> TryTakeAsync(Mission mission, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.EmployeeId)) return false;
            Employee? employee = await _Database.Employees.ReadAsync(mission.EmployeeId, token).ConfigureAwait(false);
            if (employee == null || employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote) return false;
            if (_Running.ContainsKey(mission.Id)) return true;

            DutyEnum duty = DutyResolver.OfOrBuild(mission);
            if (!RemoteDuties.Allows(duty))
            {
                await FailAsync(mission, new[] { MissionStatusEnum.Pending }, employee.Name + " is a remote employee and cannot take a " + duty + " stage: a remote employee returns reports and data, and never changes a repository.", token).ConfigureAwait(false);
                return true;
            }

            RemoteAgent? agent = await _Database.RemoteAgents.ReadAsync(employee.Id, token).ConfigureAwait(false);
            if (agent == null || agent.State != RemoteAgentStateEnum.Available)
            {
                string why = agent == null ? "it has no agent" : agent.State switch
                {
                    RemoteAgentStateEnum.Draft => "it was announced and nobody has accepted it into a tree yet",
                    RemoteAgentStateEnum.CardChanged => "its Agent Card changed and waits for a person to accept it",
                    _ => "its agent cannot be reached" + (agent.LastError == null ? "" : " (" + agent.LastError + ")")
                };
                _Missions.Context.MissionWaitCoordinator.NoteWait(mission, new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.RemoteUnavailable,
                    Summary = employee.Name + " is a remote employee, and " + why + "."
                }, MissionWaitGateEnum.Other, "RemoteUnavailable");
                return true;
            }

            if (!String.IsNullOrEmpty(mission.RequestedByEmployeeId)
                && !await _Consult.EmployeeMayAsync(mission.TenantId ?? Constants.DefaultTenantId, mission.RequestedByEmployeeId, employee.Id, mission.LineageId, token).ConfigureAwait(false))
            {
                await FailAsync(mission, new[] { MissionStatusEnum.Pending }, "The employee that dispatched this stage lacks ConsultOutside for " + employee.Name + ", a remote employee.", token).ConfigureAwait(false);
                return true;
            }

            if (!_Running.TryAdd(mission.Id, employee.Id)) return true;
            bool started = false;
            try
            {
                DateTime now = DateTime.UtcNow;
                if (!await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.Pending }, MissionStatusEnum.Assigned, m => { m.AssignedUtc = now; }, token).ConfigureAwait(false)) return true;
                if (!await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.Assigned }, MissionStatusEnum.InProgress, m => { m.StartedUtc = now; }, token).ConfigureAwait(false)) return true;
                _Missions.Context.MissionWaitCoordinator.NoteLeftPending(mission);

                AgentTask task = new AgentTask
                {
                    TenantId = mission.TenantId,
                    Kind = AgentTaskKindEnum.Mission,
                    State = AgentTaskStateEnum.Submitted,
                    CallerKind = String.IsNullOrEmpty(mission.RequestedByEmployeeId) ? AgentTaskCallerKindEnum.Person : AgentTaskCallerKindEnum.Employee,
                    CallerEmployeeId = mission.RequestedByEmployeeId,
                    Title = mission.Title,
                    Instructions = mission.Description,
                    VesselId = mission.VesselId,
                    MissionId = mission.Id,
                    Hop = 1,
                    Depth = 1,
                    EmployeeId = employee.Id,
                    RevisionId = employee.CurrentRevisionId,
                    LineageId = mission.LineageId,
                    Duty = duty,
                    TriggerKind = WorkTriggerKindEnum.RemoteTask
                };
                await _Database.AgentTasks.CreateAsync(task, "Stage " + mission.Id + " was sent to remote employee " + employee.Name + ".", token).ConfigureAwait(false);
                started = true;
                _ = Task.Run(() => RunAsync(mission.Id, employee, agent, task));
                return true;
            }
            catch (Exception) when (mission.Status == MissionStatusEnum.Assigned || mission.Status == MissionStatusEnum.InProgress)
            {
                // Nothing was sent and no task holds the stage, so it waits for the next pass instead of staying InProgress.
                await _Missions.Transitions.TryTransitionAsync(mission, new[] { mission.Status }, MissionStatusEnum.Pending, m => { m.StartedUtc = null; }, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
            finally
            {
                if (!started) _Running.TryRemove(mission.Id, out _);
            }
        }

        /// <summary>
        /// Requeue the stages that were being sent when the Admiral stopped: their tasks fail, and the stages start again. An
        /// operations stage fails instead, because the agent may have run it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many stages were requeued.</returns>
        public async Task<int> RecoverAsync(CancellationToken token = default)
        {
            int requeued = 0;
            foreach (AgentTask task in await _Database.AgentTasks.EnumerateUnfinishedAsync(500, token).ConfigureAwait(false))
            {
                if (task.Kind != AgentTaskKindEnum.Mission || task.TriggerKind != WorkTriggerKindEnum.RemoteTask || String.IsNullOrEmpty(task.MissionId) || _Running.ContainsKey(task.MissionId)) continue;
                task.State = AgentTaskStateEnum.Failed;
                task.ErrorText = "The Admiral restarted while the agent had the stage.";
                task.CompletedUtc = DateTime.UtcNow;
                await _Database.AgentTasks.TransitionAsync(task, task.ErrorText, token).ConfigureAwait(false);
                Mission? mission = await _Database.Missions.ReadAsync(task.MissionId, token).ConfigureAwait(false);
                if (mission != null && await FailRunOnceAsync(mission, token).ConfigureAwait(false)) continue;
                if (mission != null && await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress }, MissionStatusEnum.Pending,
                    m => { m.StartedUtc = null; }, token).ConfigureAwait(false)) requeued++;
            }

            // The Admiral may have stopped after it took a stage and before it stored the task, so no task names the stage.
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress })
            {
                foreach (Mission mission in await _Database.Missions.EnumerateByStatusAsync(status, token).ConfigureAwait(false))
                {
                    if (!String.IsNullOrEmpty(mission.CaptainId) || String.IsNullOrEmpty(mission.EmployeeId) || _Running.ContainsKey(mission.Id)) continue;
                    Employee? employee = await _Database.Employees.ReadAsync(mission.EmployeeId, token).ConfigureAwait(false);
                    if (employee == null || employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote) continue;
                    if (status == MissionStatusEnum.InProgress && await FailRunOnceAsync(mission, token).ConfigureAwait(false)) continue;
                    if (await _Missions.Transitions.TryTransitionAsync(mission, new[] { status }, MissionStatusEnum.Pending, m => { m.StartedUtc = null; }, token).ConfigureAwait(false)) requeued++;
                }
            }

            if (requeued > 0) _Missions.Context.MissionWaitCoordinator.RequestDispatch();
            return requeued;
        }

        #endregion

        #region Private-Methods

        private async Task RunAsync(string missionId, Employee employee, RemoteAgent agent, AgentTask task)
        {
            using CancellationTokenSource ended = new CancellationTokenSource();
            try
            {
                Mission? mission = await _Database.Missions.ReadAsync(missionId, Stopping).ConfigureAwait(false);
                if (mission == null) return;
                _ = WithdrawWhenStoppedAsync(missionId, task.Id, ended.Token);
                string text = RemoteStageText.Compose(mission, await PriorStageAsync(mission, Stopping).ConfigureAwait(false), StageSubmissionTools.KindFor(DutyResolver.OfOrBuild(mission)));
                RemoteRunResult result = await _Sender.SendAsync(employee, agent, task, text, async accepted =>
                {
                    task.State = AgentTaskStateEnum.Working;
                    await _Database.AgentTasks.TransitionAsync(task, "The agent took it.", CancellationToken.None).ConfigureAwait(false);
                }, Stopping).ConfigureAwait(false);
                if (Stopping.IsCancellationRequested) return;

                mission = await _Database.Missions.ReadAsync(missionId, CancellationToken.None).ConfigureAwait(false);
                if (mission == null || mission.Status != MissionStatusEnum.InProgress)
                {
                    await EndTaskAsync(task, AgentTaskStateEnum.Canceled, null, "The stage left InProgress while the agent had it.").ConfigureAwait(false);
                    return;
                }

                if (result.State == AgentTaskStateEnum.Completed)
                {
                    await CompleteAsync(mission, employee, task, result).ConfigureAwait(false);
                    return;
                }

                string error = result.Error ?? "The agent ended the task " + result.State + "." + (result.Text == null ? "" : "\n" + result.Text);
                await EndTaskAsync(task, AgentTaskStateEnum.Failed, null, error).ConfigureAwait(false);
                if (result.Unreachable)
                {
                    await RecoverAsync(mission, employee, error).ConfigureAwait(false);
                    return;
                }

                await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, employee.Name + " (remote) did not finish the stage: " + error, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "stage " + missionId + " of remote employee " + employee.Id + " failed: " + ex.Message);
                if (!Stopping.IsCancellationRequested) await FailAbandonedAsync(missionId, employee, task, ex.Message).ConfigureAwait(false);
            }
            finally
            {
                ended.Cancel();
                _Running.TryRemove(missionId, out _);
                _Missions.Context.MissionWaitCoordinator.RequestDispatch();
            }
        }

        // An operations stage that an agent may have taken is never sent a second time.
        private async Task<bool> FailRunOnceAsync(Mission mission, CancellationToken token)
        {
            if (!RecoveryDecisionTable.RunsOnce(mission)) return false;
            await FailAsync(mission, new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress },
                "The Admiral restarted while the agent had the stage. It was not sent again: " + RecoveryDecisionTable.RunsOnceReason, token).ConfigureAwait(false);
            return true;
        }

        // Nothing follows the stage any more, so it must not stay InProgress. A stage that already moved on is left as it is.
        private async Task FailAbandonedAsync(string missionId, Employee employee, AgentTask task, string detail)
        {
            string error = "Armada could not finish the stage of " + employee.Name + " (remote): " + detail;
            try
            {
                if (task.State == AgentTaskStateEnum.Submitted || task.State == AgentTaskStateEnum.Working) await EndTaskAsync(task, AgentTaskStateEnum.Failed, null, error).ConfigureAwait(false);
                Mission? mission = await _Database.Missions.ReadAsync(missionId, CancellationToken.None).ConfigureAwait(false);
                if (mission != null && mission.Status == MissionStatusEnum.InProgress) await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, error, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "stage " + missionId + " could not be failed and is requeued at the next start: " + ex.Message);
            }
        }

        // The prior stage's handoff, rendered for a reader that can fetch nothing more: it is all the agent will see of the work.
        private async Task<HandoffRendering?> PriorStageAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.DependsOnMissionId)) return null;
            Mission? prior = await _Database.Missions.ReadAsync(mission.DependsOnMissionId, token).ConfigureAwait(false);
            if (prior == null || !MissionHandoffService.IsPipelineHandoffPrepared(mission, prior)) return null;
            HandoffArtifactService artifacts = new HandoffArtifactService(_Database, _Logging);
            HandoffArtifact artifact = await artifacts.ReadForLaunchAsync(prior, token).ConfigureAwait(false);
            List<HandoffArtifact> earlier = await artifacts.ReadEarlierChainAsync(prior, token).ConfigureAwait(false);
            await artifacts.MarkOutsideOutputAsync(prior, artifact, earlier, token).ConfigureAwait(false);
            HandoffReader reader = new HandoffReader { HasMcpTools = false, CanReadFiles = false };
            return HandoffRenderer.RenderChainWithBudget(artifact, earlier, reader, HandoffRenderer.ResolveBudget(reader, _Settings.HandoffBudgetTokens));
        }

        // A stage that someone cancelled or restarted is cancelled at the agent too, instead of running on for nobody.
        private async Task WithdrawWhenStoppedAsync(string missionId, string taskId, CancellationToken ended)
        {
            try
            {
                while (true)
                {
                    await Task.Delay(_Settings.RemoteEmployees.PollIntervalMs, ended).ConfigureAwait(false);
                    Mission? mission = await _Database.Missions.ReadAsync(missionId, ended).ConfigureAwait(false);
                    if (mission != null && mission.Status == MissionStatusEnum.InProgress) continue;
                    _Sender.Withdraw(taskId);
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                // The agent ended first.
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "stage " + missionId + " is no longer watched for a cancel: " + ex.Message);
            }
        }

        private async Task CompleteAsync(Mission mission, Employee employee, AgentTask task, RemoteRunResult result)
        {
            DutyEnum duty = DutyResolver.OfOrBuild(mission);
            StageSubmissionKindEnum? contract = StageSubmissionTools.KindFor(duty);
            if (contract.HasValue)
            {
                // An agent that answers with text alone, as another Admiral's employee does, puts the object in its text.
                string? data = String.IsNullOrWhiteSpace(result.DataJson) ? RemoteStageText.DataIn(result.RawText) : result.DataJson;
                if (data == null)
                {
                    await EndTaskAsync(task, AgentTaskStateEnum.Failed, null, "No data part came back for the " + contract.Value + " contract.").ConfigureAwait(false);
                    await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, employee.Name + " (remote) returned no data part, and a " + duty + " stage needs one that meets the "
                        + contract.Value + " contract.", CancellationToken.None).ConfigureAwait(false);
                    return;
                }

                StageSubmitResult submitted = await new StageSubmissionService(_Database, _Logging, _Settings.Concurrency.MaxHierarchyDepth)
                    .SubmitAsync(mission, contract.Value, data, StageSubmissionSourceEnum.Native, CancellationToken.None).ConfigureAwait(false);
                if (!submitted.Accepted)
                {
                    string errors = String.Join(" ", submitted.Errors.Take(10));
                    await EndTaskAsync(task, AgentTaskStateEnum.Failed, null, "The data part does not meet the " + contract.Value + " contract: " + errors).ConfigureAwait(false);
                    await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, employee.Name + " (remote) returned data that does not meet the " + contract.Value + " contract: " + errors, CancellationToken.None).ConfigureAwait(false);
                    return;
                }
            }

            mission.AgentOutput = result.Text ?? RemoteResultText.Wrap("(no text)", employee.Handle ?? employee.Name);
            mission.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Missions.UpdateAsync(mission, CancellationToken.None).ConfigureAwait(false);
            await EndTaskAsync(task, AgentTaskStateEnum.Completed, result.Text, null).ConfigureAwait(false);
            Captain stand = new Captain("remote " + (employee.Handle ?? employee.Name)) { Id = "cpt_remote_" + employee.Id, TenantId = mission.TenantId };
            await _Missions.HandleCompletionAsync(stand, mission.Id, CancellationToken.None).ConfigureAwait(false);
            _Logging.Info(_Header + "stage " + mission.Id + " completed by remote employee " + employee.Id);
        }

        private async Task RecoverAsync(Mission mission, Employee employee, string error)
        {
            // The failed task of this run is stored already; the ones before it are the recoveries this stage has spent.
            int unreached = await _Database.RemoteAgents.CountUnreachedStageTasksAsync(mission.Id, employee.Id, CancellationToken.None).ConfigureAwait(false);
            mission.RemoteUnavailableRecoveries = Math.Max(0, unreached - 1);
            WorkRecoveryVerdict verdict = new UnlandedWorkRecovery(_Settings).Decide(mission, RecoveryCauseEnum.RemoteUnavailable, LandingModeEnum.None);
            if (verdict.Action == WorkRecoveryActionEnum.Requeue)
            {
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.RemoteUnavailable);
                _Logging.Info(_Header + "stage " + mission.Id + " requeued (" + verdict.Row.Name + ", " + mission.RemoteUnavailableRecoveries + " of " + verdict.Limit + "): " + error);
                await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.InProgress }, MissionStatusEnum.Pending, m => { m.StartedUtc = null; }, CancellationToken.None).ConfigureAwait(false);
                return;
            }

            await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, (verdict.Reason ?? ("The agent of " + employee.Name + " could not be reached.")) + " " + error, CancellationToken.None).ConfigureAwait(false);
        }

        private async Task FailAsync(Mission mission, MissionStatusEnum[] from, string reason, CancellationToken token)
        {
            _Logging.Warn(_Header + "stage " + mission.Id + " failed: " + reason);
            await _Missions.Transitions.TryTransitionAsync(mission, from, MissionStatusEnum.Failed, m =>
            {
                m.FailureReason = reason.Length > 4000 ? reason.Substring(0, 4000) : reason;
                m.CompletedUtc = DateTime.UtcNow;
            }, token).ConfigureAwait(false);
            if (from.Contains(MissionStatusEnum.Pending)) _Missions.Context.MissionWaitCoordinator.NoteLeftPending(mission);
        }

        private async Task EndTaskAsync(AgentTask task, AgentTaskStateEnum state, string? result, string? error)
        {
            task.State = state;
            task.ResultText = result != null && result.Length > AgentTaskService.MaxResultLength ? result.Substring(0, AgentTaskService.MaxResultLength) : result;
            task.ErrorText = error != null && error.Length > AgentTaskService.MaxResultLength ? error.Substring(0, AgentTaskService.MaxResultLength) : error;
            task.CompletedUtc = DateTime.UtcNow;
            await _Database.AgentTasks.TransitionAsync(task, error ?? "The agent finished the stage.", CancellationToken.None).ConfigureAwait(false);
        }

        #endregion
    }
}
