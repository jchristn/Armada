namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Retuning (AG-3.6): a change to the definition of an employee below the caller, in named classes, with the provenance
    /// the server derives and never the caller. A person's change is Person; an agent's is PersonDirected only when it
    /// cites the message in which a person accepted the diff, and SelfInitiated otherwise, which must cite evidence and
    /// passes the retune guards. An agent never retunes itself, anyone above it or outside its subtree, and nothing it
    /// does widens authority or secrets. A field a person locked is refused. The change takes effect at once, starts a
    /// trial or a shadow run, or is written as a project profile override when it is aimed at one vessel or fleet.
    /// </summary>
    public class RetuneService
    {
        #region Public-Members

        /// <summary>
        /// Insights, from which a preview takes how the employee did, or null.
        /// </summary>
        public Insights.InsightsService? Insights { get; set; } = null;

        /// <summary>
        /// Starts trials and shadow runs. Required for a retune that asks for one.
        /// </summary>
        public TrialService? Trials { get; set; } = null;

        /// <summary>
        /// Writes the skills of an employee: the directory's <see cref="EmployeeSkillService"/> unless set. Null refuses a
        /// retune of the Skills class.
        /// </summary>
        public IEmployeeSkillWriter? Skills { get; set; } = null;

        /// <summary>
        /// Called after a retune is stored (employee.retuned).
        /// </summary>
        public Action<OrganizationChangeEvent>? OnRetuned { get; set; } = null;

        /// <summary>
        /// The guards. The Admiral sets its own, which tells clients of a trip; without it the service keeps one of its own.
        /// </summary>
        public LoopGuard Guard { get; set; }

        #endregion

        #region Private-Members

        private const int MaxInstructionsLength = 65536;
        private const int RevisionScan = 200;
        private const string OrdersField = "StandingOrders";
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly ArmadaSettings _Settings;
        private readonly Func<DateTime> _UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which stores the revisions.</param>
        /// <param name="settings">Settings, for the guards.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RetuneService(DatabaseDriver database, EmployeeService employees, ArmadaSettings settings, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            Guard = new LoopGuard(database, settings, quiet, new FreezeRegistry(database, quiet), _UtcNow);
            Skills = new EmployeeSkillService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a retune would do, and what would refuse it, without changing anything.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Retune.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request changes nothing or holds a wrong value.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        public async Task<RetunePreview> PreviewAsync(AuthContext caller, string id, RetuneRequest request, CancellationToken token = default)
        {
            RetunePlan plan = await PlanAsync(caller, id, request, token).ConfigureAwait(false);
            return plan.Preview;
        }

        /// <summary>
        /// Retune an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Retune.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What it did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request changes nothing or holds a wrong value.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when it is refused: Locked, EvidenceRequired, TrialRequired and others.</exception>
        /// <exception cref="GuardTrippedException">Thrown when a retune guard refuses it.</exception>
        public async Task<RetuneResult> RetuneAsync(AuthContext caller, string id, RetuneRequest request, CancellationToken token = default)
        {
            using IDisposable held = await Guard.Acts.AcquireAsync("retune:" + id, token).ConfigureAwait(false);
            RetunePlan plan = await PlanAsync(caller, id, request, token).ConfigureAwait(false);
            RetunePreview preview = plan.Preview;
            RetuneClassEnum first = preview.Classes.Count == 0 ? RetuneClassEnum.Instructions : preview.Classes[0];
            // A refusal the caller can act on (evidence, locks, reach) comes before a guard that would trip anyway.
            List<OrganizationRefusal> others = preview.Refusals.Where(r => r.Code != GuardTrippedException.ErrorCode).ToList();
            if (others.Count > 0)
            {
                RetuneTelemetry.Retuned(preview.Origin, first, "refused");
                throw OrganizationWriteResults.Refused(others);
            }

            if (plan.Trip != null)
            {
                plan.Trip.LineageId = caller.LineageId;
                await Guard.RecordAsync(plan.Trip, token).ConfigureAwait(false);
                RetuneTelemetry.Retuned(preview.Origin, first, "refused");
                throw new GuardTrippedException(plan.Trip);
            }

            if (preview.Refusals.Count > 0)
            {
                RetuneTelemetry.Retuned(preview.Origin, first, "refused");
                // Only a shadow run that is too long is left here: it leaves its trip as every guard does.
                if (Trials != null && request.Trial != null) await Trials.RefuseAsync(plan.Before, request.Trial, preview.Refusals, token).ConfigureAwait(false);
                throw OrganizationWriteResults.Refused(preview.Refusals);
            }

            RetuneResult result = new RetuneResult { Preview = preview };
            if (preview.Effect == RetuneEffectEnum.WritesProjectOverride)
            {
                result.ProjectProfile = await WriteOverrideAsync(caller, plan, request, token).ConfigureAwait(false);
                result.Employee = plan.Before;
                RetuneTelemetry.Retuned(preview.Origin, first, "activated");
                await RaiseAsync(caller, plan, preview, null, null, token).ConfigureAwait(false);
                return result;
            }

            if (request.Instructions != null) plan.Update.PromptTemplateName = await StoreInstructionsAsync(plan.Before, request.Instructions, token).ConfigureAwait(false);
            if (preview.Effect == RetuneEffectEnum.StartsTrial || preview.Effect == RetuneEffectEnum.StartsShadowRun)
            {
                EmployeeWriteResult prepared = await _Employees.PrepareAsync(caller, id, plan.Update, plan.Note, token).ConfigureAwait(false);
                OrganizationWriteResults.Require(prepared);
                EmployeeRevision draft = prepared.Revision!;
                Stamp(plan, caller, draft);
                draft.State = EmployeeRevisionStateEnum.Trial;
                await _Database.EmployeeRevisions.CreateDraftAsync(draft, token).ConfigureAwait(false);
                result.Revision = draft;
                result.Employee = plan.Before;
                result.Trial = await Trials!.StartForRevisionAsync(caller, plan.Before, draft, request.Trial!, request.Reason, token).ConfigureAwait(false);
                RetuneTelemetry.Retuned(preview.Origin, first, "trial");
                await RaiseAsync(caller, plan, preview, draft.Id, result.Trial.Id, token).ConfigureAwait(false);
                return result;
            }

            EmployeeWriteResult written = await _Employees.UpdateStampedAsync(caller, id, plan.Update, plan.Note, revision => Stamp(plan, caller, revision), token).ConfigureAwait(false);
            result.Employee = OrganizationWriteResults.Require(written);
            result.Revision = written.Revision;
            if (request.SkillIds != null) await Skills!.WriteAsync(plan.Before.TenantId!, plan.Before.Id, request.SkillIds, token).ConfigureAwait(false);
            RetuneTelemetry.Retuned(preview.Origin, first, "activated");
            await RaiseAsync(caller, plan, preview, written.Revision?.Id, null, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// The locks on an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        public async Task<EmployeeLocks> ReadLocksAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            return await LocksOfAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Lock an employee, or fields of its definition, against retuning. A signed-in person's act. Fields already locked
        /// stay locked.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Lock.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks after it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a field is not one a lock may name.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        public async Task<EmployeeLocks> LockAsync(AuthContext caller, string id, EmployeeLockRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);
            PersonProof.Require(caller, "lock an employee against retuning");
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            List<string> fields = Fields(request.Fields);
            List<EmployeeLock> locks = await _Database.EmployeeLocks.EnumerateAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            foreach (string field in fields.Where(f => !locks.Any(l => l.Field == f)))
                locks.Add(new EmployeeLock { TenantId = employee.TenantId, EmployeeId = employee.Id, Field = field, LockedByUserId = caller.UserId, Reason = request.Reason, CreatedUtc = _UtcNow() });
            await _Database.EmployeeLocks.ReplaceAsync(employee.TenantId!, employee.Id, locks, token).ConfigureAwait(false);
            return await LocksOfAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove locks from an employee. A signed-in person's act.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="fields">Fields to unlock, or null or empty for every lock.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks after it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        public async Task<EmployeeLocks> UnlockAsync(AuthContext caller, string id, List<string>? fields, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            PersonProof.Require(caller, "unlock an employee");
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            List<EmployeeLock> locks = await _Database.EmployeeLocks.EnumerateAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            List<string> removed = fields == null || fields.Count == 0 ? locks.Select(l => l.Field).ToList() : Fields(fields);
            await _Database.EmployeeLocks.ReplaceAsync(employee.TenantId!, employee.Id, locks.Where(l => !removed.Contains(l.Field)).ToList(), token).ConfigureAwait(false);
            return await LocksOfAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Check that an agent may change a standing order of an employee below it, as the retune that is. An order is not a
        /// revision of the definition, so evidence, trials and the interval guard do not apply; locks, the hard limits and the
        /// count of the agent's authority do. A person, and an employee that sets its own order, are not retuning.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="target">The employee that follows the order.</param>
        /// <param name="change">StandingOrder for what the order asks, WakeTuning for when it wakes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or target is null.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when the change is refused.</exception>
        public async Task RequireOrderChangeAsync(AuthContext caller, Employee target, RetuneClassEnum change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(target);
            if (!IsOrderRetune(caller, target)) return;
            RetunePreview preview = new RetunePreview { EmployeeId = target.Id, EmployeeName = target.Name, Origin = EmployeeRevisionOriginEnum.SelfInitiated };
            preview.Classes.Add(change);
            preview.Changes.Add(new DefinitionChange { Field = OrdersField, Class = change });
            await CheckReachAsync(caller, target, preview, token).ConfigureAwait(false);
            await CheckLocksAsync(target, preview, token).ConfigureAwait(false);
            await CheckAuthorityLimitAsync(caller, target, preview, token).ConfigureAwait(false);
            if (preview.Refusals.Count == 0) return;
            RetuneTelemetry.Retuned(preview.Origin, change, "refused");
            throw OrganizationWriteResults.Refused(preview.Refusals);
        }

        /// <summary>
        /// Record a standing order an agent changed on an employee below it as the retune it was.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="target">The employee that follows the order.</param>
        /// <param name="change">StandingOrder or WakeTuning.</param>
        /// <param name="order">The order as stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task OrderChangedAsync(AuthContext caller, Employee target, RetuneClassEnum change, StandingOrder order, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(order);
            if (!IsOrderRetune(caller, target)) return;
            RetunePlan plan = new RetunePlan { Before = target };
            plan.Preview.EmployeeId = target.Id;
            plan.Preview.EmployeeName = target.Name;
            plan.Preview.Origin = EmployeeRevisionOriginEnum.SelfInitiated;
            plan.Preview.Classes.Add(change);
            plan.Preview.Effect = RetuneEffectEnum.Activates;
            RetuneTelemetry.Retuned(plan.Preview.Origin, change, "activated");
            await RaiseAsync(caller, plan, plan.Preview, null, null, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<RetunePlan> PlanAsync(AuthContext caller, string id, RetuneRequest request, CancellationToken token)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);
            // Read the employee first: an id the caller cannot see is not found, whatever else the request holds.
            Employee before = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (request.Instructions != null && (request.Instructions.Trim().Length == 0 || request.Instructions.Length > MaxInstructionsLength))
                throw new ArgumentException("Instructions must hold text, at most " + MaxInstructionsLength + " characters.");
            if (request.Instructions != null && request.PromptTemplateName != null) throw new ArgumentException("Send Instructions or PromptTemplateName, not both.");
            if (request.VesselId != null && request.FleetId != null) throw new ArgumentException("Aim a retune at a vessel or a fleet, not both.");

            RetunePlan plan = new RetunePlan { Before = before };
            RetunePreview preview = plan.Preview;
            preview.EmployeeId = before.Id;
            preview.EmployeeName = before.Name;
            preview.Classes = ClassesOf(request);
            if (preview.Classes.Count == 0) throw new ArgumentException("A retune changes at least one thing: instructions, skills, duties, routing or turn settings.");
            if (before.Status == EmployeeStatusEnum.Retired) Refuse(preview, "InvalidRequest", before.Name + " is retired. Restore it first.");
            if (before.IsBuiltIn) Refuse(preview, "InvalidRequest", "A built-in employee is not retuned. Hire one of your own and retune that.");
            if (request.SkillIds != null && Skills == null) Refuse(preview, "InvalidRequest", "Skills cannot be attached yet. Retune the other classes.");

            plan.Note = new EmployeeChangeNote { Reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(), Evidence = EvidenceOf(request) };
            preview.Origin = await OriginAsync(caller, request, preview, token).ConfigureAwait(false);
            await CheckReachAsync(caller, before, preview, token).ConfigureAwait(false);
            if (preview.Origin == EmployeeRevisionOriginEnum.SelfInitiated) await CheckEvidenceAsync(before, request, preview, token).ConfigureAwait(false);

            plan.Update = UpdateOf(request);
            EmployeeDefinition current = EmployeeDefinition.From(before, await TemplateTextAsync(before, token).ConfigureAwait(false));
            EmployeeDefinition after = current;
            if (request.VesselId == null && request.FleetId == null)
            {
                EmployeeWriteResult prepared = await _Employees.PrepareAsync(caller, id, plan.Update, plan.Note, token).ConfigureAwait(false);
                if (prepared.Status != EmployeeWriteStatusEnum.Ok) OrganizationWriteResults.Require(prepared);
                after = prepared.Revision!.Definition;
                if (request.Instructions != null)
                {
                    after.PromptTemplateName = InstructionsTemplateName(before, 0);
                    after.PromptTemplateContent = request.Instructions;
                }
            }

            if (Insights != null) preview.Performance = await Insights.ReadPerformanceAsync(caller, before.Id, token).ConfigureAwait(false);
            preview.Changes = DefinitionDiff.Compare(current, after);
            if (request.SkillIds != null) preview.Changes.Add(new DefinitionChange { Field = "Skills", Class = RetuneClassEnum.Skills, After = String.Join(", ", request.SkillIds) });
            if (request.VesselId != null || request.FleetId != null) await PlanOverrideAsync(caller, before, request, preview, token).ConfigureAwait(false);
            else if (preview.Changes.Count == 0) Refuse(preview, "InvalidRequest", "The change is the definition in use already.");

            await CheckLocksAsync(before, preview, token).ConfigureAwait(false);
            preview.MatchesRevision = await MatchAsync(before, current, after, token).ConfigureAwait(false);
            if (preview.Origin == EmployeeRevisionOriginEnum.SelfInitiated) plan.Trip = await CheckGuardsAsync(before, preview, token).ConfigureAwait(false);
            if (plan.Trip != null) Refuse(preview, GuardTrippedException.ErrorCode, plan.Trip.Detail);

            await DecideEffectAsync(caller, before, request, preview, token).ConfigureAwait(false);
            preview.Explanation = Explain(preview);
            if (preview.Origin == EmployeeRevisionOriginEnum.SelfInitiated && preview.Refusals.Count > 0 && !String.IsNullOrEmpty(caller.ConversationId) && String.IsNullOrWhiteSpace(request.ConfirmationMessageId))
                preview.Explanation += " This is how it stands on your own initiative. When a person here asked for the change, show them this diff; after they accept it, send retune_employee with the id of that message as confirmationMessageId, and neither evidence nor the retune guards are needed.";
            return plan;
        }

        private async Task<EmployeeRevisionOriginEnum> OriginAsync(AuthContext caller, RetuneRequest request, RetunePreview preview, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return String.IsNullOrEmpty(caller.ConversationId) ? EmployeeRevisionOriginEnum.Person : EmployeeRevisionOriginEnum.PersonDirected;
            if (String.IsNullOrWhiteSpace(request.ConfirmationMessageId)) return EmployeeRevisionOriginEnum.SelfInitiated;

            // A person's acceptance is a message a person wrote in the conversation the agent works in, after the agent showed the
            // change there. The message that started the conversation accepts nothing, and a run outside one has nobody to ask.
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            ConversationMessage? message = String.IsNullOrEmpty(caller.ConversationId) ? null : await _Database.ConversationMessages.ReadAsync(tenantId, request.ConfirmationMessageId.Trim(), token).ConfigureAwait(false);
            if (message == null || message.Role != ConversationMessageRoleEnum.User || !String.Equals(message.ConversationId, caller.ConversationId, StringComparison.Ordinal))
            {
                Refuse(preview, "EvidenceRequired", "Message " + request.ConfirmationMessageId + " is not a person's message in this conversation. Cite the message in which the person accepted the diff.");
                return EmployeeRevisionOriginEnum.SelfInitiated;
            }

            ConversationMessagePage earlier = await _Database.ConversationMessages.EnumerateAsync(tenantId, message.ConversationId, message.Sequence, 50, token).ConfigureAwait(false);
            if (earlier.Messages.Any(m => m.Role == ConversationMessageRoleEnum.Assistant && m.Sequence < message.Sequence)) return EmployeeRevisionOriginEnum.PersonDirected;
            Refuse(preview, "EvidenceRequired", "Message " + message.Id + " came before you answered, so it accepts no diff. Show the person the diff of preview_retune and cite the message in which they accept it.");
            return EmployeeRevisionOriginEnum.SelfInitiated;
        }

        // The records the revision links: what was cited, and the message in which a person accepted the change.
        private static List<string>? EvidenceOf(RetuneRequest request)
        {
            List<string>? evidence = request.Evidence?.ToList();
            if (String.IsNullOrWhiteSpace(request.ConfirmationMessageId)) return evidence;
            evidence ??= new List<string>();
            string confirmation = request.ConfirmationMessageId.Trim();
            if (!evidence.Contains(confirmation)) evidence.Add(confirmation);
            return evidence;
        }

        // The hard limits of an agent: never itself, never above itself, never outside its subtree.
        private async Task CheckReachAsync(AuthContext caller, Employee target, RetunePreview preview, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return;
            if (target.Id == caller.EmployeeId)
            {
                Refuse(preview, "Forbidden", "An employee never retunes itself. Ask your manager, or propose the change to a person.");
                return;
            }

            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(target.TenantId!, target.Id, token).ConfigureAwait(false);
            if (!chain.Any(e => e.Id == caller.EmployeeId)) Refuse(preview, "Forbidden", target.Name + " is not below you. An employee retunes only its own team.");
        }

        private async Task CheckEvidenceAsync(Employee target, RetuneRequest request, RetunePreview preview, CancellationToken token)
        {
            List<string> cited = (request.Evidence ?? new List<string>()).Where(e => !String.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).Distinct().ToList();
            if (cited.Count == 0)
            {
                Refuse(preview, "EvidenceRequired", "A self-initiated retune must cite evidence: missions (msn_), stage outcomes (sto_), findings (fnd_), memories (mem_) or the retrospectives (rtp_) of lineages that concern " + target.Name + ".");
                return;
            }

            foreach (string evidence in cited)
            {
                RetuneEvidenceCheck check = await CheckOneAsync(target, evidence, token).ConfigureAwait(false);
                preview.Evidence.Add(check);
                if (!check.Found || !check.ConcernsEmployee)
                    Refuse(preview, "EvidenceRequired", evidence + (check.Found ? " does not concern " + target.Name + "." : " was not found.") + " Cite records of the employee you retune.");
            }
        }

        private async Task<RetuneEvidenceCheck> CheckOneAsync(Employee target, string id, CancellationToken token)
        {
            string tenantId = target.TenantId!;
            RetuneEvidenceCheck check = new RetuneEvidenceCheck { Id = id, Kind = "unknown" };
            string? missionId = null;
            if (id.StartsWith(Constants.MissionIdPrefix, StringComparison.Ordinal))
            {
                check.Kind = "mission";
                missionId = id;
            }
            else if (id.StartsWith(Constants.StageOutcomeIdPrefix, StringComparison.Ordinal))
            {
                check.Kind = "stage_outcome";
                StageOutcome? outcome = await _Database.StageOutcomes.ReadAsync(id, token).ConfigureAwait(false);
                if (outcome != null && String.Equals(outcome.TenantId, tenantId, StringComparison.Ordinal)) missionId = outcome.MissionId;
                else return check;
            }
            else if (id.StartsWith(Constants.MemoryIdPrefix, StringComparison.Ordinal))
            {
                check.Kind = "memory";
                Memory? memory = await _Database.Memories.ReadAsync(tenantId, id, token).ConfigureAwait(false);
                if (memory == null) return check;
                check.Found = true;
                check.Detail = memory.SourceMissionId == null ? "memory" : "memory from mission " + memory.SourceMissionId;
                missionId = memory.SourceMissionId;
                if (missionId == null) return check;
            }
            else if (id.StartsWith(Constants.RetrospectiveIdPrefix, StringComparison.Ordinal))
            {
                check.Kind = "retrospective";
                LineageRetrospective? retrospective = await _Database.LineageRetrospectives.ReadAsync(id, token).ConfigureAwait(false);
                if (retrospective == null || !String.Equals(retrospective.TenantId, tenantId, StringComparison.Ordinal)) return check;
                check.Found = true;
                check.ConcernsEmployee = retrospective.EmployeeIds.Contains(target.Id);
                check.Detail = "retrospective of lineage " + retrospective.LineageId;
                return check;
            }
            else if (id.StartsWith(Constants.FindingIdPrefix, StringComparison.Ordinal))
            {
                check.Kind = "finding";
                Finding? finding = await _Database.Findings.ReadAsync(id, token).ConfigureAwait(false);
                if (finding == null || !String.Equals(finding.TenantId, tenantId, StringComparison.Ordinal)) return check;
                check.Found = true;
                // About its work, or raised by it about its own instructions.
                check.ConcernsEmployee = finding.AddresseeEmployeeId == target.Id || (finding.SubjectKind == FindingSubjectKindEnum.Instructions && finding.AuthorEmployeeId == target.Id);
                check.Detail = finding.State + ": " + (finding.Scenario.Length > 200 ? finding.Scenario.Substring(0, 200) + "..." : finding.Scenario);
                return check;
            }
            else
            {
                return check;
            }

            Mission? mission = await _Database.Missions.ReadAsync(tenantId, missionId!, token).ConfigureAwait(false);
            if (mission == null) return check;
            check.Found = true;
            check.ConcernsEmployee = String.Equals(mission.EmployeeId, target.Id, StringComparison.Ordinal);
            check.Detail ??= mission.Status + ": " + mission.Title;
            if (mission.Status == MissionStatusEnum.Failed)
            {
                EnumerationResult<Mission> since = await _Database.Missions.EnumerateAsync(tenantId, new EnumerationQuery { Employee = target.Id, CreatedAfter = mission.CreatedUtc, MaxResults = 100 }, token).ConfigureAwait(false);
                check.Recurred = since.Objects.Any(m => m.Id != mission.Id && m.EmployeeId == target.Id && m.Status == MissionStatusEnum.Failed);
            }

            return check;
        }

        private async Task CheckLocksAsync(Employee target, RetunePreview preview, CancellationToken token)
        {
            List<EmployeeLock> locks = await _Database.EmployeeLocks.EnumerateAsync(target.TenantId!, target.Id, token).ConfigureAwait(false);
            if (locks.Count == 0) return;
            bool whole = locks.Any(l => l.Field == EmployeeLock.WholeDefinition);
            preview.LockedFields = preview.Changes.Select(c => c.Field).Where(f => whole || locks.Any(l => l.Field == f)).Distinct().ToList();
            if (preview.LockedFields.Count > 0)
                Refuse(preview, "Locked", "A person locked " + (whole ? "the definition of " + target.Name : String.Join(", ", preview.LockedFields)) + " against retuning. Ask the person to unlock it.");
        }

        private async Task<int?> MatchAsync(Employee target, EmployeeDefinition current, EmployeeDefinition after, CancellationToken token)
        {
            if (DefinitionDiff.SameContent(current, after)) return null;
            EnumerationResult<EmployeeRevision> revisions = await _Database.EmployeeRevisions.EnumerateAsync(target.TenantId!, target.Id, new EnumerationQuery { MaxResults = RevisionScan }, token).ConfigureAwait(false);
            EmployeeRevision? match = revisions.Objects.FirstOrDefault(r => r.Id != target.CurrentRevisionId && r.State != EmployeeRevisionStateEnum.Draft && DefinitionDiff.SameContent(r.Definition, after));
            return match?.Number;
        }

        // The retune guards, for a change an employee starts by itself.
        private async Task<GuardEvent?> CheckGuardsAsync(Employee target, RetunePreview preview, CancellationToken token)
        {
            DateTime now = _UtcNow();
            GuardSettings limits = await Guard.Policy.EffectiveAsync(target.TenantId, target.Id, null, token).ConfigureAwait(false);
            GuardLimitSettings interval = limits.RetuneInterval;
            GuardLimitSettings evidence = limits.RetuneEvidence;
            if (preview.MatchesRevision.HasValue && limits.RetuneOscillation.Enabled)
            {
                preview.NeedsApproval = true;
                return Trip(target, GuardEnum.RetuneOscillation, 1, 1, now,
                    "The change brings back the definition of revision " + preview.MatchesRevision.Value + " of " + target.Name + ". Going back and forth needs a person: ask one to make it.");
            }

            if (!interval.Enabled) return null;
            EnumerationResult<EmployeeRevision> revisions = await _Database.EmployeeRevisions.EnumerateAsync(target.TenantId!, target.Id, new EnumerationQuery { MaxResults = RevisionScan }, token).ConfigureAwait(false);
            DateTime from = now.AddHours(-interval.Limit);
            // Revision 1 is the hire, which no retune made.
            long recent = revisions.Objects.Count(r => r.Number > 1 && r.Origin == EmployeeRevisionOriginEnum.SelfInitiated && r.CreatedUtc >= from);
            if (recent >= 1)
                return Trip(target, GuardEnum.RetuneInterval, 1, recent, now, target.Name + " was retuned by an employee in the last " + interval.Limit + " hours. One self-initiated retune per interval; wait, or ask a person.");

            // A retune is judged on work: enough finished missions under the definition in use since it was written.
            if (!evidence.Enabled) return null;
            EmployeeRevision? last = revisions.Objects.Where(r => r.State == EmployeeRevisionStateEnum.Active).OrderByDescending(r => r.CreatedUtc).FirstOrDefault();
            DateTime since = last?.CreatedUtc ?? target.CreatedUtc;
            EnumerationResult<Mission> missions = await _Database.Missions.EnumerateAsync(target.TenantId!, new EnumerationQuery { Employee = target.Id, CreatedAfter = since, MaxResults = 1000 }, token).ConfigureAwait(false);
            long finished = missions.Objects.Count(m => m.EmployeeId == target.Id && !m.IsEvaluation && (m.Status == MissionStatusEnum.Complete || m.Status == MissionStatusEnum.Failed));
            if (finished < evidence.Limit)
                return Trip(target, GuardEnum.RetuneInterval, evidence.Limit, finished, now,
                    target.Name + " finished " + finished + " missions under its definition in use and a self-initiated retune needs " + evidence.Limit + ". Wait for more work, or ask a person.");
            return null;
        }

        private static GuardEvent Trip(Employee target, GuardEnum guard, long limit, long used, DateTime now, string detail)
        {
            return new GuardEvent
            {
                TenantId = target.TenantId, Guard = guard, Action = GuardDecisionTable.For(guard).Action, EmployeeId = target.Id,
                Limit = limit, Used = used, Detail = detail, CreatedUtc = now
            };
        }

        private async Task DecideEffectAsync(AuthContext caller, Employee target, RetuneRequest request, RetunePreview preview, CancellationToken token)
        {
            if (request.VesselId != null || request.FleetId != null)
            {
                preview.Effect = RetuneEffectEnum.WritesProjectOverride;
                if (request.Trial != null) Refuse(preview, "InvalidRequest", "A change aimed at a vessel or fleet is not tried. Leave Trial out.");
            }
            else if (request.Trial != null)
            {
                preview.Effect = request.Trial.Kind == RetuneTrialKindEnum.Shadow ? RetuneEffectEnum.StartsShadowRun : RetuneEffectEnum.StartsTrial;
                if (Trials == null) Refuse(preview, "InvalidRequest", "Trials are not available on this server.");
                else preview.Refusals.AddRange(await Trials.CheckAsync(caller, target, request.Trial, token).ConfigureAwait(false));
            }
            else
            {
                preview.Effect = RetuneEffectEnum.Activates;
                if (await TrialRequiredAsync(caller, target, token).ConfigureAwait(false))
                    Refuse(preview, "TrialRequired", "The authority your retune rests on requires a trial. Send it again with Trial.");
            }

            await CheckAuthorityLimitAsync(caller, target, preview, token).ConfigureAwait(false);
            if (preview.Refusals.Count > 0) preview.Effect = preview.NeedsApproval ? RetuneEffectEnum.BecomesRequest : RetuneEffectEnum.Refused;
            preview.Allowed = preview.Refusals.Count == 0;
        }

        // The Retune items of an agent that reach the employee.
        private async Task<List<AuthorityItem>> RetuneItemsAsync(AuthContext caller, Employee target, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return new List<AuthorityItem>();
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(target.TenantId!, target.Id, token).ConfigureAwait(false);
            AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.Retune).With(AuthorityScopeKindEnum.Subtree, target.Id);
            foreach (Employee above in chain) demand.With(AuthorityScopeKindEnum.Subtree, above.Id);
            DateTime now = _UtcNow();
            List<AuthorityItem> held = await _Database.AuthorityItems.EnumerateHeldAsync(target.TenantId!, caller.EmployeeId!, token).ConfigureAwait(false);
            return held.Where(i => i.Kind == AuthorityKindEnum.Retune && i.RevokedUtc == null && (!i.ExpiresUtc.HasValue || i.ExpiresUtc > now)
                && AuthorityKindCatalog.Reaches(i.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.Subtree).ToList(), demand)).ToList();
        }

        private async Task<bool> TrialRequiredAsync(AuthContext caller, Employee target, CancellationToken token)
        {
            List<AuthorityItem> items = await RetuneItemsAsync(caller, target, token).ConfigureAwait(false);
            return items.Count > 0 && items.All(i => i.TrialRequired);
        }

        // RetuneLimit counts the retunes the agent wrote in its whole subtree within the item's period.
        private async Task CheckAuthorityLimitAsync(AuthContext caller, Employee target, RetunePreview preview, CancellationToken token)
        {
            List<AuthorityItem> items = (await RetuneItemsAsync(caller, target, token).ConfigureAwait(false)).Where(i => i.RetuneLimit.HasValue).ToList();
            if (items.Count == 0) return;
            List<Employee> team = await _Database.Employees.EnumerateSubtreeAsync(target.TenantId!, caller.EmployeeId!, token).ConfigureAwait(false);
            List<EmployeeRevision> written = new List<EmployeeRevision>();
            foreach (Employee member in team.Where(e => e.Id != caller.EmployeeId))
            {
                EnumerationResult<EmployeeRevision> page = await _Database.EmployeeRevisions.EnumerateAsync(target.TenantId!, member.Id, new EnumerationQuery { MaxResults = RevisionScan }, token).ConfigureAwait(false);
                written.AddRange(page.Objects.Where(r => r.Number > 1 && String.Equals(r.AuthorEmployeeId, caller.EmployeeId, StringComparison.Ordinal)));
            }

            DateTime now = _UtcNow();
            bool within = false;
            foreach (AuthorityItem held in items)
            {
                DateTime since = now.AddHours(-(held.RetunePeriodHours ?? 24));
                long orders = await _Database.StandingOrders.CountRetunesSinceAsync(target.TenantId!, caller.EmployeeId!, since, token).ConfigureAwait(false);
                within = within || written.Count(r => r.CreatedUtc >= since) + orders < held.RetuneLimit!.Value;
            }

            if (!within)
            {
                AuthorityItem item = items[0];
                Refuse(preview, "RetuneLimitReached", "You made " + item.RetuneLimit + " retunes in the last " + (item.RetunePeriodHours ?? 24) + " hours, the limit of your authority. Wait, or ask your manager.");
            }
        }

        private async Task PlanOverrideAsync(AuthContext caller, Employee target, RetuneRequest request, RetunePreview preview, CancellationToken token)
        {
            if (preview.Classes.Any(c => c != RetuneClassEnum.Instructions) || request.Instructions != null)
                Refuse(preview, "InvalidRequest", "Only instructions are aimed at a vessel or fleet: send AdditionalInstructions or PromptTemplateName.");
            if (request.VesselId != null && await _Database.Vessels.ReadAsync(target.TenantId!, request.VesselId, token).ConfigureAwait(false) == null)
                throw new KeyNotFoundException("Vessel not found: " + request.VesselId + ".");
            if (request.FleetId != null && await _Database.Fleets.ReadAsync(target.TenantId!, request.FleetId, token).ConfigureAwait(false) == null)
                throw new KeyNotFoundException("Fleet not found: " + request.FleetId + ".");
            ProjectProfile? profile = await FindProfileAsync(target, request, token).ConfigureAwait(false);
            preview.ProjectProfileId = profile?.Id;
            EmployeeOverride? existing = profile?.EmployeeOverrides.FirstOrDefault(o => o.EmployeeId == target.Id || String.Equals(o.EmployeeName, target.Name, StringComparison.Ordinal));
            preview.Changes.Clear();
            if (request.PromptTemplateName != null && request.PromptTemplateName != existing?.PromptTemplateName)
                preview.Changes.Add(new DefinitionChange { Field = "PromptTemplateName", Class = RetuneClassEnum.Instructions, Before = existing?.PromptTemplateName, After = request.PromptTemplateName });
            if (request.AdditionalInstructions != null && request.AdditionalInstructions != existing?.AdditionalInstructions)
                preview.Changes.Add(new DefinitionChange { Field = "AdditionalInstructions", Class = RetuneClassEnum.Instructions, Before = existing?.AdditionalInstructions, After = request.AdditionalInstructions });
            if (preview.Changes.Count == 0) Refuse(preview, "InvalidRequest", "The override is in place already.");
        }

        private async Task<ProjectProfile?> FindProfileAsync(Employee target, RetuneRequest request, CancellationToken token)
        {
            List<ProjectProfile> profiles = await _Database.ProjectProfiles.EnumerateAllAsync(new ProjectProfileQuery
            {
                TenantId = target.TenantId,
                Scope = request.VesselId != null ? ProjectProfileScopeEnum.Vessel : ProjectProfileScopeEnum.Fleet,
                VesselId = request.VesselId,
                FleetId = request.FleetId
            }, token).ConfigureAwait(false);
            return profiles.Where(p => p.Active).OrderByDescending(p => p.IsDefault).ThenBy(p => p.CreatedUtc).FirstOrDefault();
        }

        private async Task<ProjectProfile> WriteOverrideAsync(AuthContext caller, RetunePlan plan, RetuneRequest request, CancellationToken token)
        {
            Employee target = plan.Before;
            ProjectProfile? profile = await FindProfileAsync(target, request, token).ConfigureAwait(false);
            bool create = profile == null;
            profile ??= new ProjectProfile
            {
                TenantId = target.TenantId,
                UserId = caller.UserId ?? target.UserId,
                Name = target.Name + " on " + (request.VesselId ?? request.FleetId),
                Scope = request.VesselId != null ? ProjectProfileScopeEnum.Vessel : ProjectProfileScopeEnum.Fleet,
                VesselId = request.VesselId,
                FleetId = request.FleetId
            };
            EmployeeOverride? entry = profile.EmployeeOverrides.FirstOrDefault(o => o.EmployeeId == target.Id || String.Equals(o.EmployeeName, target.Name, StringComparison.Ordinal));
            if (entry == null)
            {
                entry = new EmployeeOverride { EmployeeName = target.Name, EmployeeId = target.Id };
                profile.EmployeeOverrides.Add(entry);
            }

            if (request.PromptTemplateName != null) entry.PromptTemplateName = request.PromptTemplateName;
            if (request.AdditionalInstructions != null) entry.AdditionalInstructions = request.AdditionalInstructions.Length == 0 ? null : request.AdditionalInstructions;
            entry.Enabled = true;
            profile.LastUpdateUtc = _UtcNow();
            return create ? await _Database.ProjectProfiles.CreateAsync(profile, token).ConfigureAwait(false) : await _Database.ProjectProfiles.UpdateAsync(profile, token).ConfigureAwait(false);
        }

        // New instructions become a template of the employee's own, named for the revision, so that a rollback restores them.
        private async Task<string> StoreInstructionsAsync(Employee target, string text, CancellationToken token)
        {
            EnumerationResult<EmployeeRevision> revisions = await _Database.EmployeeRevisions.EnumerateAsync(target.TenantId!, target.Id, new EnumerationQuery { MaxResults = 1 }, token).ConfigureAwait(false);
            int next = (revisions.Objects.FirstOrDefault()?.Number ?? 0) + 1;
            string name = InstructionsTemplateName(target, next);
            while (await _Database.PromptTemplates.ExistsByNameAsync(name, token).ConfigureAwait(false)) name = InstructionsTemplateName(target, ++next);
            await _Database.PromptTemplates.CreateAsync(new PromptTemplate
            {
                TenantId = target.TenantId,
                UserId = target.UserId,
                Scope = target.Scope,
                Name = name,
                Category = "employee",
                Description = "Instructions of " + target.Name + " from revision " + next + ".",
                Content = text
            }, token).ConfigureAwait(false);
            return name;
        }

        private static string InstructionsTemplateName(Employee target, int revision)
        {
            return "employee." + target.Id + ".r" + revision.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private async Task<string?> TemplateTextAsync(Employee employee, CancellationToken token)
        {
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(employee.PromptTemplateName, token).ConfigureAwait(false);
            return template?.Content;
        }

        private static void Stamp(RetunePlan plan, AuthContext caller, EmployeeRevision revision)
        {
            revision.Origin = plan.Preview.Origin;
            bool agent = !String.IsNullOrEmpty(caller.EmployeeId);
            revision.AuthorEmployeeId = agent ? caller.EmployeeId : null;
            revision.AuthorUserId = plan.Preview.Origin == EmployeeRevisionOriginEnum.Person ? caller.UserId : null;
            revision.DirectedByUserId = plan.Preview.Origin == EmployeeRevisionOriginEnum.PersonDirected ? caller.UserId : null;
        }

        // Records the retune as an event with the attribution columns (AG-2.26), then tells the WebSocket.
        private async Task RaiseAsync(AuthContext caller, RetunePlan plan, RetunePreview preview, string? revisionId, string? trialId, CancellationToken token)
        {
            Employee target = plan.Before;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(target.TenantId!, target.Id, token).ConfigureAwait(false);
            bool agent = !String.IsNullOrEmpty(caller.EmployeeId);
            ArmadaEvent recorded = new ArmadaEvent(OrganizationChangeEvent.RetunedEventType, target.Name + " was retuned (" + String.Join(", ", preview.Classes) + "): " + preview.Effect + ".")
            {
                TenantId = target.TenantId,
                UserId = caller.UserId,
                EntityType = "employee",
                EntityId = target.Id,
                EmployeeId = agent ? caller.EmployeeId : null,
                RevisionId = revisionId,
                ExecutiveId = chain.FirstOrDefault(e => e.ParentEmployeeId == null)?.Id,
                LineageId = caller.LineageId,
                TriggerKind = agent ? WorkTriggerKindEnum.Employee : WorkTriggerKindEnum.Person
            };
            await _Database.Events.CreateAsync(recorded, token).ConfigureAwait(false);
            Raise(plan, preview, revisionId, trialId);
        }

        private void Raise(RetunePlan plan, RetunePreview preview, string? revisionId, string? trialId)
        {
            OnRetuned?.Invoke(new OrganizationChangeEvent
            {
                EventType = OrganizationChangeEvent.RetunedEventType,
                TenantId = plan.Before.TenantId,
                UserId = plan.Before.UserId,
                EmployeeId = plan.Before.Id,
                RevisionId = revisionId,
                Origin = preview.Origin,
                Classes = preview.Classes,
                Effect = preview.Effect,
                TrialId = trialId,
                ChangedUtc = _UtcNow()
            });
        }

        private async Task<Employee> ReadAsync(AuthContext caller, string id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("An employee id is required.");
            return await _Employees.ReadAsync(caller, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Employee not found: " + id + ". List the employees to see their names and ids.");
        }

        private async Task<EmployeeLocks> LocksOfAsync(Employee employee, CancellationToken token)
        {
            return new EmployeeLocks
            {
                EmployeeId = employee.Id,
                Locks = await _Database.EmployeeLocks.EnumerateAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false),
                LockableFields = new List<string> { EmployeeLock.WholeDefinition }.Concat(DefinitionDiff.Fields).ToList()
            };
        }

        private static List<string> Fields(List<string>? requested)
        {
            if (requested == null || requested.Count == 0) return new List<string> { EmployeeLock.WholeDefinition };
            List<string> fields = new List<string>();
            foreach (string field in requested)
            {
                string? known = field == EmployeeLock.WholeDefinition ? field : DefinitionDiff.Fields.FirstOrDefault(f => String.Equals(f, field?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (known == null) throw new ArgumentException("Field '" + field + "' cannot be locked. Lock one of: *, " + String.Join(", ", DefinitionDiff.Fields) + ".");
                if (!fields.Contains(known)) fields.Add(known);
            }

            return fields;
        }

        private static List<RetuneClassEnum> ClassesOf(RetuneRequest request)
        {
            List<RetuneClassEnum> classes = new List<RetuneClassEnum>();
            if (request.Instructions != null || request.PromptTemplateName != null || request.AdditionalInstructions != null) classes.Add(RetuneClassEnum.Instructions);
            if (request.SkillIds != null) classes.Add(RetuneClassEnum.Skills);
            if (request.Duties != null) classes.Add(RetuneClassEnum.Duties);
            if (request.Routing != null) classes.Add(RetuneClassEnum.Routing);
            if (request.TurnSettings != null) classes.Add(RetuneClassEnum.WakeTuning);
            return classes;
        }

        private static bool IsOrderRetune(AuthContext caller, Employee target)
        {
            return !String.IsNullOrEmpty(caller.EmployeeId) && !String.Equals(caller.EmployeeId, target.Id, StringComparison.Ordinal);
        }

        private static EmployeeUpdateRequest UpdateOf(RetuneRequest request)
        {
            EmployeeUpdateRequest update = new EmployeeUpdateRequest
            {
                PromptTemplateName = request.VesselId == null && request.FleetId == null ? request.PromptTemplateName : null,
                Duties = request.Duties?.ToList(),
                TurnSettings = request.TurnSettings,
                Reason = request.Reason,
                Evidence = request.Evidence?.ToList()
            };
            RetuneRouting? routing = request.Routing;
            if (routing == null) return update;
            if (routing.DefaultCaptainId != null)
            {
                update.DefaultCaptainId = routing.DefaultCaptainId;
                update.DefaultCaptainIdPresent = true;
            }

            update.CaptainPriorities = routing.CaptainPriorities;
            update.Ladder = routing.Ladder;
            if (routing.SelectionStrategy.HasValue) update.SelectionStrategy = routing.SelectionStrategy;
            update.PriorityAvailability = routing.PriorityAvailability;
            update.PriorityExhaustion = routing.PriorityExhaustion;
            if (routing.FirstResponseTimeoutMs.HasValue) update.FirstResponseTimeoutMs = routing.FirstResponseTimeoutMs;
            if (routing.StageBudgetMinutes.HasValue) update.StageBudgetMinutes = routing.StageBudgetMinutes;
            if (routing.OverrunAction.HasValue) update.OverrunAction = routing.OverrunAction;
            return update;
        }

        private static void Refuse(RetunePreview preview, string code, string message)
        {
            if (!preview.Refusals.Any(r => r.Code == code && r.Message == message)) preview.Refusals.Add(OrganizationWriteResults.Refusal(code, message));
        }

        private static string Explain(RetunePreview preview)
        {
            if (preview.Refusals.Count > 0) return "Refused: " + preview.Refusals[0].Message;
            string what = preview.Changes.Count + " field" + (preview.Changes.Count == 1 ? "" : "s") + " of " + preview.EmployeeName;
            switch (preview.Effect)
            {
                case RetuneEffectEnum.StartsTrial: return "Writes a revision of " + what + " and tries it on a share of real missions.";
                case RetuneEffectEnum.StartsShadowRun: return "Writes a revision of " + what + " and replays past missions against it, read only.";
                case RetuneEffectEnum.WritesProjectOverride: return "Writes an override of " + what + " into the project profile; the definition stays.";
                default: return "Changes " + what + " at once, as a new revision (" + preview.Origin + ").";
            }
        }

        #endregion
    }
}
