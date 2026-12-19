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
    /// of to a captain. A returned data part is checked against the duty's contract and stored as the stage's submission; a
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
            finally
            {
                if (!started) _Running.TryRemove(mission.Id, out _);
            }
        }

        /// <summary>
        /// Requeue the stages that were being sent when the Admiral stopped: their tasks fail, and the stages start again.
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
                if (mission != null && await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress }, MissionStatusEnum.Pending,
                    m => { m.StartedUtc = null; }, token).ConfigureAwait(false)) requeued++;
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
                string text = mission.Title + "\n\n" + (mission.Description ?? String.Empty);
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
            }
            finally
            {
                ended.Cancel();
                _Running.TryRemove(missionId, out _);
                _Missions.Context.MissionWaitCoordinator.RequestDispatch();
            }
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
                if (String.IsNullOrWhiteSpace(result.DataJson))
                {
                    await EndTaskAsync(task, AgentTaskStateEnum.Failed, null, "No data part came back for the " + contract.Value + " contract.").ConfigureAwait(false);
                    await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, employee.Name + " (remote) returned no data part, and a " + duty + " stage needs one that meets the "
                        + contract.Value + " contract.", CancellationToken.None).ConfigureAwait(false);
                    return;
                }

                StageSubmitResult submitted = await new StageSubmissionService(_Database, _Logging, _Settings.Concurrency.MaxHierarchyDepth)
                    .SubmitAsync(mission, contract.Value, result.DataJson, StageSubmissionSourceEnum.Native, CancellationToken.None).ConfigureAwait(false);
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
            int used = await _Database.RemoteAgents.CountUnreachedStageTasksAsync(mission.Id, employee.Id, CancellationToken.None).ConfigureAwait(false);
            int limit = _Settings.RemoteEmployees.MaxRecoveries;
            // The stage was running at its agent when the agent was lost.
            MissionStatusEnum stopped = MissionStatusEnum.InProgress;
            RecoveryTableRow row = RecoveryDecisionTable.Find(new RecoveryTableKey
            {
                Status = stopped,
                LandingMode = LandingModeEnum.None,
                Cause = RecoveryCauseEnum.RemoteUnavailable,
                Budget = used <= limit ? RecoveryBudgetStateEnum.Within : RecoveryBudgetStateEnum.Exhausted,
                DutyKind = RecoveryDecisionTable.KindOf(DutyResolver.OfOrBuild(mission))
            });
            if (row.Action == WorkRecoveryActionEnum.Requeue)
            {
                _Logging.Info(_Header + "stage " + mission.Id + " requeued (" + row.Name + ", " + used + " of " + limit + "): " + error);
                await _Missions.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.InProgress }, MissionStatusEnum.Pending, m => { m.StartedUtc = null; }, CancellationToken.None).ConfigureAwait(false);
                return;
            }

            string reason = RecoveryDecisionTable.RenderReason(row, RecoveryCauseEnum.RemoteUnavailable, used, limit, null) ?? ("The agent of " + employee.Name + " could not be reached.");
            await FailAsync(mission, new[] { MissionStatusEnum.InProgress }, reason + " " + error, CancellationToken.None).ConfigureAwait(false);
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
