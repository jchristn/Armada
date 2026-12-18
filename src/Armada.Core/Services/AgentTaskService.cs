namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The task record and assigning work (AG-3.4), and what reaches the management turns of an employee (AG-3.5). A manager
    /// assigns an objective, a voyage, a mission or a question to a direct report. A voyage or a mission is dispatched at once
    /// under the manager's own Dispatch authority. An objective or a question is filed for the report's turns. Each makes a
    /// task, and the end of the task goes back to the manager as a completion notice. Thread safe.
    /// </summary>
    public sealed class AgentTaskService
    {
        #region Public-Members

        /// <summary>
        /// Most history steps a task detail lists.
        /// </summary>
        public const int MaxEvents = 200;

        /// <summary>
        /// Longest result kept on a task.
        /// </summary>
        public const int MaxResultLength = 8000;

        /// <summary>
        /// What assign_work can assign. A consult is asked with consult_employee instead.
        /// </summary>
        public static IReadOnlyList<string> AssignableKinds { get; } = Enum.GetNames<AgentTaskKindEnum>().Where(k => k != nameof(AgentTaskKindEnum.Consult)).ToList();

        /// <summary>
        /// Where notes for the turns of employees are filed. Null until the Admiral's turns start; an objective or a question
        /// assigned before that waits as Submitted until a sweep files it.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Called with every task that was made or changed state, or null.
        /// </summary>
        public Action<AgentTaskChange>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[AgentTaskService] ";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly LineageContext _Lineages;
        private readonly IAdmiralService? _Admiral;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service, which decides whether the assigner may dispatch.</param>
        /// <param name="lineages">Lineages, whose guard bounds the delegation depth.</param>
        /// <param name="admiral">Admiral, which dispatches a voyage or a mission. Null refuses those kinds.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, authority, lineages or logging is null.</exception>
        public AgentTaskService(DatabaseDriver database, AuthorityService authority, LineageContext lineages, IAdmiralService? admiral, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Admiral = admiral;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Assign work from the calling employee to one of its direct reports.
        /// </summary>
        /// <param name="caller">The run of the assigning employee.</param>
        /// <param name="request">What is assigned.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, or why none was made.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="GuardTrippedException">The assignment would nest deeper than the delegation depth allows, or go past the hop limit.</exception>
        /// <exception cref="FrozenException">A freeze holds the work.</exception>
        public async Task<AssignWorkResult> AssignAsync(AuthContext caller, AssignWorkRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            AssignWorkResult result = await TryAssignAsync(caller, request, token).ConfigureAwait(false);
            AgentTaskTelemetry.Count(result.Task != null ? AgentTaskTelemetry.Accepted : AgentTaskTelemetry.Refused);
            if (result.Code != null) AgentActScope.Refused(result.Code);
            return result;
        }

        /// <summary>
        /// One page of the tasks the caller may see: an administrator those of the tenant, anyone else those they asked for or
        /// that run for them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<AgentTask>> EnumerateAsync(AuthContext caller, EnumerationQuery query, AgentTaskCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.AgentTasks.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
        }

        /// <summary>
        /// A task with its history.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such task, or the caller may not see it.</exception>
        public async Task<AgentTaskDetail> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            AgentTask? task = String.IsNullOrWhiteSpace(id) ? null : await _Database.AgentTasks.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (task == null || !await CanSeeAsync(caller, task, token).ConfigureAwait(false)) throw new KeyNotFoundException("Task not found: " + id + ". List the tasks to see their ids.");
            if (!AgentTaskStates.IsFinal(task.State)) task = await SettleAsync(task, token).ConfigureAwait(false);
            return new AgentTaskDetail { Task = task, Events = await _Database.AgentTasks.EnumerateEventsAsync(task.Id, MaxEvents, token).ConfigureAwait(false) };
        }

        /// <summary>
        /// Bring the tasks that stand for a voyage or a mission up to date with it. The Admiral calls it when either changes.
        /// </summary>
        /// <param name="voyageId">Voyage id, or null.</param>
        /// <param name="missionId">Mission id, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many tasks changed.</returns>
        public async Task<int> SettleWorkAsync(string? voyageId, string? missionId, CancellationToken token = default)
        {
            int changed = 0;
            foreach (AgentTask task in await _Database.AgentTasks.EnumerateUnfinishedForWorkAsync(voyageId, missionId, token).ConfigureAwait(false))
            {
                AgentTaskStateEnum before = task.State;
                if ((await SettleAsync(task, token).ConfigureAwait(false)).State != before) changed++;
            }

            return changed;
        }

        /// <summary>
        /// Bring every unfinished task up to date: the work it stands for, its objective, and a filing that never happened
        /// because the turns had not started.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many tasks changed.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int changed = 0;
            foreach (AgentTask task in await _Database.AgentTasks.EnumerateUnfinishedAsync(500, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (task.InboxItemId == null && IsTurnKind(task.Kind) && Turns != null)
                    {
                        Employee? employee = task.EmployeeId == null ? null : await _Database.Employees.ReadAsync(task.EmployeeId, token).ConfigureAwait(false);
                        if (employee != null) await FileAsync(task, employee, token).ConfigureAwait(false);
                    }

                    AgentTaskStateEnum before = task.State;
                    if ((await SettleAsync(task, token).ConfigureAwait(false)).State != before) changed++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "sweep of task " + task.Id + " failed: " + ex.Message);
                }
            }

            return changed;
        }

        /// <summary>
        /// Settle the tasks a turn read, when the turn ended. A question is answered by the turn's reply. An objective is taken
        /// up, and ends with the objective. A turn that failed fails the tasks it held.
        /// </summary>
        /// <param name="turn">The turn.</param>
        /// <param name="finished">Whether it finished with a reply.</param>
        /// <param name="reply">The reply, or the error.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many tasks changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<int> OnTurnEndedAsync(Turn turn, bool finished, string? reply, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            List<string> held = (await _Database.EmployeeInbox.EnumerateByTurnAsync(turn.Id, token).ConfigureAwait(false)).Select(i => i.Id).ToList();
            if (held.Count == 0) return 0;
            int changed = 0;
            foreach (AgentTask task in await _Database.AgentTasks.EnumerateByInboxItemsAsync(held, token).ConfigureAwait(false))
            {
                if (AgentTaskStates.IsFinal(task.State)) continue;
                task.TurnId = turn.Id;
                string? text = Clip(reply);
                if (!finished)
                {
                    if (turn.State == TurnStateEnum.Cancelled) continue;
                    task.State = AgentTaskStateEnum.Failed;
                    task.ErrorText = text ?? "The turn that read the task failed.";
                    if (await MoveAsync(task, "The turn that read it failed: " + task.ErrorText, token).ConfigureAwait(false)) changed++;
                    continue;
                }

                if (task.Kind == AgentTaskKindEnum.Question)
                {
                    task.State = AgentTaskStateEnum.Completed;
                    task.ResultText = text ?? "(no reply)";
                    if (await MoveAsync(task, "Answered.", token).ConfigureAwait(false)) changed++;
                }
                else if (task.State == AgentTaskStateEnum.Submitted)
                {
                    task.State = AgentTaskStateEnum.Working;
                    task.ResultText = text;
                    if (await MoveAsync(task, "Taken up: " + (text ?? "(no reply)"), token).ConfigureAwait(false)) changed++;
                }
            }

            return changed;
        }

        /// <summary>
        /// Tell the manager of the employee that asked for a proposal: the request arrives in its turns, where it may take the
        /// request on with act_for_team if it holds ActForTeam. Only a manager with the Manage duty hears it.
        /// </summary>
        /// <param name="proposal">The new proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a manager was told.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public async Task<bool> OnProposalCreatedAsync(Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (Turns == null || proposal.Status != ProposalStatusEnum.Pending || String.IsNullOrEmpty(proposal.EmployeeId)) return false;
            Employee? asker = await _Database.Employees.ReadAsync(proposal.EmployeeId, token).ConfigureAwait(false);
            if (asker == null || String.IsNullOrEmpty(asker.ParentEmployeeId)) return false;
            Employee? manager = await _Database.Employees.ReadAsync(asker.ParentEmployeeId, token).ConfigureAwait(false);
            if (manager == null || manager.Status != EmployeeStatusEnum.Active || !manager.Duties.Contains(DutyEnum.Manage)) return false;
            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = manager.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = manager.Id,
                SenderEmployeeId = asker.Id,
                SenderUserId = proposal.UserId,
                LineageId = proposal.LineageId,
                DedupeKey = "team-request:" + proposal.Id,
                Body = asker.Name + ", who reports to you, asks for something outside its authority (proposal " + proposal.Id + "): " + proposal.SummaryText
                    + (String.IsNullOrWhiteSpace(proposal.ReasonText) ? "" : " Why: " + proposal.ReasonText)
                    + " If your authority covers it, take it on with act_for_team and proposalId " + proposal.Id + ". Otherwise leave it: it waits for a person who can approve it."
            };
            return await Turns.FileAsync(manager, note, token).ConfigureAwait(false) != null;
        }

        /// <summary>
        /// Make the task that stands for a consult (AG-7.4).
        /// </summary>
        /// <param name="consult">The consult, before it is stored.</param>
        /// <param name="askerName">Name of the asker, for the history.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when consult is null.</exception>
        public async Task<AgentTask> RecordConsultAsync(Consult consult, string askerName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            AgentTask? parent = consult.LineageId == null ? null : await _Database.AgentTasks.FindWorkingOnAsync(consult.AskerEmployeeId, consult.LineageId, token).ConfigureAwait(false);
            AgentTask task = new AgentTask
            {
                TenantId = consult.TenantId,
                Kind = AgentTaskKindEnum.Consult,
                CallerKind = AgentTaskCallerKindEnum.Employee,
                CallerEmployeeId = consult.AskerEmployeeId,
                CallerUserId = consult.AskerUserId,
                CallerConversationId = consult.AskerConversationId,
                ContextId = consult.Id,
                Title = TitleOf(new AssignWorkRequest { Instructions = consult.QuestionText }),
                Instructions = consult.QuestionText,
                ParentTaskId = parent?.Id,
                Hop = consult.Hop,
                Depth = parent?.Depth ?? 1,
                EmployeeId = consult.EmployeeId,
                RevisionId = consult.RevisionId,
                ExecutiveId = consult.ExecutiveId,
                LineageId = consult.LineageId,
                Duty = consult.Duty,
                TriggerKind = WorkTriggerKindEnum.Employee
            };
            await _Database.AgentTasks.CreateAsync(task, askerName + " asked (consult " + consult.Id + ").", token).ConfigureAwait(false);
            Changed(task);
            return task;
        }

        /// <summary>
        /// Bring the task of a consult up to date with it. Its asker is told by the consult, not by a completion notice.
        /// </summary>
        /// <param name="consult">The consult.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the task changed state.</returns>
        /// <exception cref="ArgumentNullException">Thrown when consult is null.</exception>
        public async Task<bool> SettleConsultAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            AgentTask? task = consult.TaskId == null ? null : await _Database.AgentTasks.ReadAsync(consult.TaskId, token).ConfigureAwait(false);
            AgentTaskStateEnum next = AgentTaskStates.ForConsult(consult.State);
            if (task == null || task.State == next) return false;
            task.State = next;
            task.TurnId = consult.TurnId;
            task.ResultText = Clip(consult.AnswerText);
            task.ErrorText = consult.ErrorText;
            if (!await _Database.AgentTasks.TransitionAsync(task, next == AgentTaskStateEnum.Working ? "The answer is being written." : next == AgentTaskStateEnum.Completed ? "Answered." : consult.ErrorText, token).ConfigureAwait(false)) return false;
            Changed(task);
            return true;
        }

        #endregion

        #region Private-Methods

        private async Task<AssignWorkResult> TryAssignAsync(AuthContext caller, AssignWorkRequest request, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId))
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "assign_work is for an employee's run. A person dispatches work, or talks to an executive.", "PersonOnly");
            Employee? manager = await _Database.Employees.ReadAsync(caller.EmployeeId, token).ConfigureAwait(false);
            if (manager == null) return Refuse(EmployeeWriteStatusEnum.NotFound, "The employee of this run no longer exists.");
            if (String.IsNullOrWhiteSpace(request.Employee)) return Refuse(EmployeeWriteStatusEnum.Invalid, "employee is required: the id or name of one of your direct reports.");
            Employee? report = await EmployeeScopeLookup.ReadAsync(_Database, manager.TenantId, request.Employee.Trim(), caller.UserId, token).ConfigureAwait(false);
            if (report == null || !String.Equals(report.ParentEmployeeId, manager.Id, StringComparison.Ordinal))
            {
                string names = String.Join(", ", (await ReadReportsAsync(manager, token).ConfigureAwait(false)).Select(e => e.Name));
                return Refuse(EmployeeWriteStatusEnum.Forbidden, (report == null ? "No employee is named " + request.Employee.Trim() + ". " : report.Name + " does not report to you. ")
                    + (names.Length == 0 ? "Nobody reports to you." : "Your direct reports are " + names + "."), "NotDirectReport");
            }

            if (report.Status != EmployeeStatusEnum.Active) return Refuse(EmployeeWriteStatusEnum.Invalid, report.Name + " is " + report.Status + " and takes no new work.");
            string? problem = await CheckRequestAsync(manager, report, request, token).ConfigureAwait(false);
            if (problem != null) return Refuse(EmployeeWriteStatusEnum.Invalid, problem);

            AgentTask? parent = String.IsNullOrEmpty(caller.LineageId) ? null : await _Database.AgentTasks.FindWorkingOnAsync(manager.Id, caller.LineageId, token).ConfigureAwait(false);
            int depth = (parent?.Depth ?? 0) + 1;
            await _Lineages.Guard.CheckDelegationDepthAsync(manager.TenantId, manager.Id, caller.LineageId, depth, token).ConfigureAwait(false);
            LineagePosition? at = await _Lineages.PositionOfAsync(caller, token).ConfigureAwait(false);
            if (at != null) await _Lineages.Guard.CheckHopAsync(manager.TenantId, manager.Id, caller.LineageId, at.Hop + 1, token).ConfigureAwait(false);
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
            Employee? root = await new OrganizationTreeService(_Database).ReadRootAsync(report.TenantId ?? Constants.DefaultTenantId, report.Id, token).ConfigureAwait(false);

            AgentTask task = new AgentTask
            {
                TenantId = report.TenantId,
                Kind = request.Kind,
                CallerKind = AgentTaskCallerKindEnum.Employee,
                CallerEmployeeId = manager.Id,
                CallerUserId = caller.UserId,
                CallerConversationId = caller.ConversationId,
                ContextId = request.ObjectiveId ?? caller.ConversationId,
                Title = TitleOf(request),
                Instructions = String.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim(),
                VesselId = String.IsNullOrWhiteSpace(request.VesselId) ? null : request.VesselId.Trim(),
                ParentTaskId = parent?.Id,
                Hop = (turn?.Hop ?? 0) + 1,
                Depth = depth,
                EmployeeId = report.Id,
                RevisionId = report.CurrentRevisionId,
                ExecutiveId = root?.Id,
                LineageId = caller.LineageId,
                ObjectiveId = String.IsNullOrWhiteSpace(request.ObjectiveId) ? null : request.ObjectiveId.Trim(),
                Duty = DutyFor(report, request.Kind),
                TriggerKind = WorkTriggerKindEnum.Employee
            };

            if (request.Kind == AgentTaskKindEnum.Voyage || request.Kind == AgentTaskKindEnum.Mission)
            {
                AssignWorkResult? refused = await DispatchAsync(caller, report, request, task, token).ConfigureAwait(false);
                if (refused != null) return refused;
                await _Database.AgentTasks.CreateAsync(task, manager.Name + " assigned it, and voyage " + task.VoyageId + " was dispatched.", token).ConfigureAwait(false);
            }
            else
            {
                await _Database.AgentTasks.CreateAsync(task, manager.Name + " assigned it.", token).ConfigureAwait(false);
                await FileAsync(task, report, token).ConfigureAwait(false);
            }

            _Logging.Info(_Header + manager.Id + " assigned " + task.Kind + " " + task.Id + " to " + report.Id);
            Changed(task);
            return new AssignWorkResult { Task = task };
        }

        private async Task<string?> CheckRequestAsync(Employee manager, Employee report, AssignWorkRequest request, CancellationToken token)
        {
            if (request.Kind == AgentTaskKindEnum.Consult) return "A consult is not assigned. Use consult_employee.";
            if (!Enum.IsDefined(request.Kind)) return "kind must be one of " + String.Join(", ", AssignableKinds) + ".";
            if (IsTurnKind(request.Kind) && !RunsTurns(report))
                return report.Name + " runs no turns of its own, so it cannot take " + (request.Kind == AgentTaskKindEnum.Question ? "a question" : "an objective")
                    + ". Assign it a Mission or a Voyage, or give it the Manage duty.";
            if ((request.Kind == AgentTaskKindEnum.Question || request.Kind == AgentTaskKindEnum.Mission) && String.IsNullOrWhiteSpace(request.Instructions))
                return "instructions are required for a " + request.Kind.ToString().ToLowerInvariant() + ".";
            if (request.Kind == AgentTaskKindEnum.Objective && String.IsNullOrWhiteSpace(request.ObjectiveId)) return "objectiveId is required for an objective.";
            if (!String.IsNullOrWhiteSpace(request.ObjectiveId))
            {
                Objective? objective = await _Database.Objectives.ReadAsync(request.ObjectiveId.Trim(), token).ConfigureAwait(false);
                if (objective == null || !String.Equals(objective.TenantId, manager.TenantId, StringComparison.Ordinal)) return "Objective not found: " + request.ObjectiveId + ".";
            }

            if (request.Kind == AgentTaskKindEnum.Voyage || request.Kind == AgentTaskKindEnum.Mission)
            {
                if (String.IsNullOrWhiteSpace(request.VesselId)) return "vesselId is required for a " + request.Kind.ToString().ToLowerInvariant() + ".";
                if (_Admiral == null) return "This server cannot dispatch work from an assignment.";
                if (request.Kind == AgentTaskKindEnum.Mission && MissionDuty(report) == null)
                    return report.Name + " has no duty that runs as a mission (it has " + String.Join(", ", report.Duties) + "). Assign it an objective or a question instead.";
            }

            return null;
        }

        private async Task<AssignWorkResult?> DispatchAsync(AuthContext caller, Employee report, AssignWorkRequest request, AgentTask task, CancellationToken token)
        {
            MissionDescription mission = new MissionDescription
            {
                Title = task.Title,
                Description = task.Instructions ?? task.Title,
                Employee = MissionDuty(report) == null ? null : report.Id
            };
            string? pipeline = String.IsNullOrWhiteSpace(request.Pipeline) ? null : request.Pipeline.Trim();
            string? pipelineId = pipeline != null && pipeline.StartsWith("ppl_", StringComparison.Ordinal) ? pipeline : null;
            string? pipelineName = pipeline != null && pipelineId == null ? pipeline : null;

            // The dispatch is the manager's act, decided as a call of dispatch with the same arguments would be.
            string json = JsonSerializer.Serialize(new
            {
                title = task.Title, vesselId = task.VesselId, pipelineId, pipeline = pipelineName, objectiveId = task.ObjectiveId,
                missions = new[] { new { title = mission.Title, description = mission.Description, employee = mission.Employee } }
            }, _Json);
            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool("dispatch", json), token).ConfigureAwait(false);
            if (!decision.IsAllowed)
            {
                return new AssignWorkResult
                {
                    Status = EmployeeWriteStatusEnum.Forbidden, Code = decision.Code ?? AuthorityDecisionTable.AuthorityRequiredCode, Decision = decision,
                    Message = "Assigning a " + request.Kind.ToString().ToLowerInvariant() + " dispatches it, which needs your Dispatch authority. " + decision.Message
                        + " Ask your manager to dispatch it, or request the authority with request_authority."
                };
            }

            if (decision.ItemIds.Count > 0) AgentActScope.Allowed(decision.ItemIds[0]);
            Voyage voyage;
            try
            {
                voyage = await _Admiral!.CreateVoyageAsync(caller, new VoyageCreationRequest
                {
                    Title = task.Title,
                    Description = task.Instructions ?? String.Empty,
                    VesselId = task.VesselId,
                    Missions = new List<MissionDescription> { mission },
                    PipelineId = pipelineId,
                    PipelineName = pipelineName,
                    ObjectiveId = task.ObjectiveId
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is KeyNotFoundException || (ex is InvalidOperationException && !(ex is FrozenException) && !(ex is GuardTrippedException)))
            {
                return Refuse(EmployeeWriteStatusEnum.Invalid, "The work could not be dispatched: " + ex.Message);
            }

            task.VoyageId = voyage.Id;
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
            if (request.Kind == AgentTaskKindEnum.Mission && missions.Count > 0) task.MissionId = missions.OrderBy(m => m.CreatedUtc).First().Id;
            task.State = AgentTaskStates.ForVoyage(voyage.Status);
            return null;
        }

        private async Task FileAsync(AgentTask task, Employee report, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null) return;
            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = report.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = report.Id,
                SenderEmployeeId = task.CallerEmployeeId,
                SenderUserId = task.CallerUserId,
                LineageId = task.LineageId,
                DedupeKey = "task:" + task.Id,
                Body = await AssignmentTextAsync(task, token).ConfigureAwait(false)
            };
            string? conversationId = await turns.FileAsync(report, note, token).ConfigureAwait(false);
            if (conversationId == null) return;
            task.ConversationId = conversationId;
            task.InboxItemId = note.Id;
            await _Database.AgentTasks.UpdateLinksAsync(task, token).ConfigureAwait(false);
        }

        private async Task<string> AssignmentTextAsync(AgentTask task, CancellationToken token)
        {
            Employee? manager = task.CallerEmployeeId == null ? null : await _Database.Employees.ReadAsync(task.CallerEmployeeId, token).ConfigureAwait(false);
            string from = manager?.Name ?? "Your manager";
            string head = task.Kind == AgentTaskKindEnum.Question
                ? from + " asks you (task " + task.Id + "): " + (task.Instructions ?? task.Title) + "\nYour reply to this answers it, and goes back to " + from + "."
                : from + " assigned you objective " + task.ObjectiveId + " (task " + task.Id + "): " + task.Title + (task.Instructions == null ? "" : "\n" + task.Instructions)
                    + "\nPlan and assign the work to your team, or dispatch it inside your authority. The task completes when the objective does.";
            return head + (task.Depth > 1 ? "\nThis assignment is " + task.Depth + " deep: the work you assign from it counts one deeper." : "");
        }

        private async Task<AgentTask> SettleAsync(AgentTask task, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(task.VoyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(task.VoyageId, token).ConfigureAwait(false);
                if (voyage == null)
                {
                    task.State = AgentTaskStateEnum.Canceled;
                    task.ErrorText = "The voyage is gone.";
                    await MoveAsync(task, task.ErrorText, token).ConfigureAwait(false);
                    return task;
                }

                AgentTaskStateEnum next = AgentTaskStates.ForVoyage(voyage.Status);
                if (next == task.State || next == AgentTaskStateEnum.Submitted) return task;
                task.State = next;
                if (next == AgentTaskStateEnum.Completed) task.ResultText = "Voyage " + voyage.Id + " (" + voyage.Title + ") is complete.";
                else if (AgentTaskStates.IsFinal(next)) task.ErrorText = "Voyage " + voyage.Id + " (" + voyage.Title + ") ended " + voyage.Status + ".";
                await MoveAsync(task, next == AgentTaskStateEnum.Working ? "The work started." : (task.ResultText ?? task.ErrorText), token).ConfigureAwait(false);
                return task;
            }

            if (task.Kind == AgentTaskKindEnum.Objective && !String.IsNullOrEmpty(task.ObjectiveId))
            {
                Objective? objective = await _Database.Objectives.ReadAsync(task.ObjectiveId, token).ConfigureAwait(false);
                AgentTaskStateEnum next = objective == null ? AgentTaskStateEnum.Canceled : AgentTaskStates.ForObjective(objective.Status);
                if (!AgentTaskStates.IsFinal(next)) return task;
                task.State = next;
                if (next == AgentTaskStateEnum.Completed) task.ResultText = "Objective " + task.ObjectiveId + " is " + objective!.Status + "." + (task.ResultText == null ? "" : " " + task.ResultText);
                else task.ErrorText = objective == null ? "The objective is gone." : "Objective " + task.ObjectiveId + " was cancelled.";
                await MoveAsync(task, task.ErrorText ?? "The objective is done.", token).ConfigureAwait(false);
            }

            return task;
        }

        private async Task<bool> MoveAsync(AgentTask task, string? text, CancellationToken token)
        {
            if (!await _Database.AgentTasks.TransitionAsync(task, text, token).ConfigureAwait(false)) return false;
            Changed(task);
            if (AgentTaskStates.IsFinal(task.State))
            {
                AgentTaskTelemetry.Count(task.State == AgentTaskStateEnum.Completed ? AgentTaskTelemetry.Completed : AgentTaskTelemetry.Failed);
                await NotifyCallerAsync(task, token).ConfigureAwait(false);
            }

            return true;
        }

        // The completion notice: the end of the task, told to the run that assigned it.
        private async Task NotifyCallerAsync(AgentTask task, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null || String.IsNullOrEmpty(task.CallerEmployeeId)) return;
            try
            {
                Employee? report = task.EmployeeId == null ? null : await _Database.Employees.ReadAsync(task.EmployeeId, token).ConfigureAwait(false);
                EmployeeInboxItem note = new EmployeeInboxItem
                {
                    TenantId = task.TenantId ?? Constants.DefaultTenantId,
                    EmployeeId = task.CallerEmployeeId,
                    SenderEmployeeId = task.EmployeeId,
                    SenderUserId = task.CallerUserId,
                    LineageId = task.LineageId,
                    DedupeKey = "task-done:" + task.Id,
                    Body = "The " + task.Kind.ToString().ToLowerInvariant() + " you assigned to " + (report?.Name ?? task.EmployeeId) + " (task " + task.Id + ", " + task.Title + ") ended "
                        + task.State + ": " + (task.ResultText ?? task.ErrorText ?? "no result was given.")
                };
                bool told = !String.IsNullOrEmpty(task.CallerConversationId) && await turns.TellAsync(task.CallerConversationId, note, token).ConfigureAwait(false);
                if (!told)
                {
                    Employee? caller = await _Database.Employees.ReadAsync(task.CallerEmployeeId, token).ConfigureAwait(false);
                    if (caller != null && caller.Status == EmployeeStatusEnum.Active && RunsTurns(caller)) await turns.FileAsync(caller, note, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "completion notice of task " + task.Id + " failed: " + ex.Message);
            }
        }

        private async Task<bool> CanSeeAsync(AuthContext caller, AgentTask task, CancellationToken token)
        {
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, task.TenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            if (!String.IsNullOrEmpty(caller.EmployeeId) && (caller.EmployeeId == task.EmployeeId || caller.EmployeeId == task.CallerEmployeeId)) return true;
            if (!String.IsNullOrEmpty(caller.UserId) && caller.UserId == task.CallerUserId) return true;
            if (String.IsNullOrEmpty(task.LineageId) || String.IsNullOrEmpty(caller.UserId)) return false;
            Lineage? lineage = await _Database.Lineages.ReadAsync(task.LineageId, token).ConfigureAwait(false);
            return lineage != null && lineage.People.Any(p => p.UserId == caller.UserId);
        }

        private async Task<List<Employee>> ReadReportsAsync(Employee manager, CancellationToken token)
        {
            List<Employee> reports = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(manager.TenantId), new EmployeeCriteria { ParentEmployeeId = manager.Id }, token).ConfigureAwait(false);
            return reports.Where(e => e.Status == EmployeeStatusEnum.Active).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Take(20).ToList();
        }

        private void Changed(AgentTask task)
        {
            try { OnChanged?.Invoke(AgentTaskChange.Of(task)); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + task.Id + " failed: " + ex.Message); }
        }

        private static AssignWorkResult Refuse(EmployeeWriteStatusEnum status, string message, string? code = null)
        {
            return new AssignWorkResult { Status = status, Message = message, Code = code };
        }

        private static bool IsTurnKind(AgentTaskKindEnum kind)
        {
            return kind == AgentTaskKindEnum.Question || kind == AgentTaskKindEnum.Objective;
        }

        private static bool RunsTurns(Employee employee)
        {
            return employee.HasOffice || employee.Duties.Contains(DutyEnum.Manage);
        }

        private static DutyEnum? MissionDuty(Employee employee)
        {
            foreach (DutyEnum duty in employee.Duties)
                if (Enum.IsDefined(duty) && DutyCatalog.For(duty).RunsAs == DutyRunKindEnum.Mission) return duty;
            return null;
        }

        private static DutyEnum? DutyFor(Employee employee, AgentTaskKindEnum kind)
        {
            if (!IsTurnKind(kind)) return MissionDuty(employee);
            if (employee.Duties.Contains(DutyEnum.Manage)) return DutyEnum.Manage;
            return employee.HasOffice ? DutyEnum.Converse : null;
        }

        private static string TitleOf(AssignWorkRequest request)
        {
            string title = !String.IsNullOrWhiteSpace(request.Title) ? request.Title.Trim() : (request.Instructions ?? request.Kind.ToString()).Trim();
            int newline = title.IndexOf('\n');
            if (newline > 0) title = title.Substring(0, newline).Trim();
            return title.Length > 200 ? title.Substring(0, 200) : title;
        }

        private static string? Clip(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string trimmed = text.Trim();
            return trimmed.Length > MaxResultLength ? trimmed.Substring(0, MaxResultLength) : trimmed;
        }

        #endregion
    }
}
