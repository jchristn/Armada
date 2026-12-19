namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Disputes (AG-7.6): a finding that was rejected and reopened, or a blocking one deferred over its author's objection, goes
    /// to the lowest common manager of the two employees, which decides it once. The decision binds both. A manager that cannot
    /// decide, or does not within the service time, passes it up, and above the root a person decides. Thread safe.
    /// </summary>
    public sealed class DisputeService
    {
        #region Public-Members

        /// <summary>
        /// Longest position, evidence or reason.
        /// </summary>
        public const int MaxTextLength = 8000;

        /// <summary>
        /// Where notes for the turns of employees are filed. Null until the Admiral's turns start; until then a person decides.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Carries a decision out on the finding. Null until the findings service registers itself.
        /// </summary>
        public IDisputeOutcomes? Outcomes { get; set; } = null;

        /// <summary>
        /// Called after each change, for clients that listen.
        /// </summary>
        public Action<DisputeChange>? OnChanged { get; set; } = null;

        /// <summary>
        /// Called when a dispute reaches a person.
        /// </summary>
        public Action<Dispute>? OnReachedPerson { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[DisputeService] ";
        private const int _MaxSweep = 500;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly LoopGuard _Guard;
        private readonly IFreezeGate _Freezes;
        private readonly Func<DateTime> _UtcNow;
        private readonly ManagerLine _Line;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="guard">The guards: service time.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="utcNow">The time, which a test moves; null for the clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, guard or logging is null.</exception>
        public DisputeService(DatabaseDriver database, LoopGuard guard, LoggingModule logging, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Freezes = new FreezeGate(database);
            _Guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            _Line = new ManagerLine(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open the dispute over a finding. The findings service calls it when a rejected finding is reopened, or when a
        /// blocking one is deferred and its author objects. One that is already open is returned.
        /// </summary>
        /// <param name="opening">The finding and both positions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispute.</returns>
        /// <exception cref="ArgumentNullException">Thrown when opening is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the finding or a position is missing.</exception>
        /// <exception cref="DisputeDecidedException">The finding was already decided.</exception>
        public async Task<Dispute> OpenAsync(DisputeOpening opening, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(opening);
            if (String.IsNullOrWhiteSpace(opening.FindingId)) throw new ArgumentException("A finding is required.", nameof(opening));
            if (String.IsNullOrWhiteSpace(opening.Author?.Text) || String.IsNullOrWhiteSpace(opening.Addressee?.Text)) throw new ArgumentException("Both positions are required.", nameof(opening));
            Dispute? existing = await _Database.Disputes.ReadAsync(opening.FindingId, token).ConfigureAwait(false);
            if (existing != null) return existing.State == DisputeStateEnum.Open ? existing : throw new DisputeDecidedException(existing);
            if (!String.IsNullOrEmpty(opening.FindingKey)) await CheckNotDecidedAsync(opening.TenantId, opening.LineageId, opening.FindingKey, token).ConfigureAwait(false);

            Employee? holder = Turns == null ? null : await _Line.CommonAsync(opening.TenantId, opening.Author.EmployeeId, opening.Addressee.EmployeeId, opening.LineageId, token).ConfigureAwait(false);
            Mission? mission = String.IsNullOrEmpty(opening.MissionId) ? null : await _Database.Missions.ReadAsync(opening.MissionId, token).ConfigureAwait(false);
            Lineage? lineage = String.IsNullOrEmpty(opening.LineageId) ? null : await _Database.Lineages.ReadAsync(opening.LineageId, token).ConfigureAwait(false);
            DateTime now = _UtcNow();
            Dispute dispute = new Dispute
            {
                Id = opening.FindingId.Trim(),
                TenantId = opening.TenantId,
                Subject = Clip(String.IsNullOrWhiteSpace(opening.Subject) ? "Finding " + opening.FindingId : opening.Subject, 500)!,
                Blocking = opening.Blocking,
                Author = Copy(opening.Author),
                Addressee = Copy(opening.Addressee),
                Level = ManagerLine.LevelOf(holder),
                HolderEmployeeId = holder?.Id,
                HeldSinceUtc = now,
                MissionId = opening.MissionId,
                VoyageId = opening.VoyageId ?? mission?.VoyageId,
                UserId = opening.UserId ?? mission?.UserId,
                FindingKey = opening.FindingKey,
                EmployeeId = opening.Author.EmployeeId,
                ExecutiveId = holder == null
                    ? await _Line.ExecutiveAsync(opening.TenantId, opening.Addressee.EmployeeId, opening.LineageId, token).ConfigureAwait(false)
                    : await _Line.ExecutiveAsync(opening.TenantId, holder.Id, opening.LineageId, token).ConfigureAwait(false),
                LineageId = opening.LineageId,
                ObjectiveId = lineage?.RootKind == LineageRootKindEnum.Objective ? lineage.RootReference : null,
                TriggerKind = WorkTriggerKindEnum.Employee,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            await _Database.Disputes.CreateAsync(dispute, token).ConfigureAwait(false);
            EscalationTelemetry.CountDispute("Opened");
            _Logging.Info(_Header + "dispute over " + dispute.Id + " goes to " + (holder?.Id ?? "a person"));
            await ArrivedAsync(dispute, holder, null, token).ConfigureAwait(false);
            return dispute;
        }

        /// <summary>
        /// Refuse a finding that was decided before in the same lineage. The findings service calls it before it files one.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="findingKey">What makes it the same finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="DisputeDecidedException">It was decided.</exception>
        public async Task CheckNotDecidedAsync(string? tenantId, string? lineageId, string findingKey, CancellationToken token = default)
        {
            Dispute? decided = await _Database.Disputes.FindDecidedAsync(tenantId, lineageId, findingKey, token).ConfigureAwait(false);
            if (decided != null) throw new DisputeDecidedException(decided);
        }

        /// <summary>
        /// Decide a dispute, or pass it up with the decision Escalate.
        /// </summary>
        /// <param name="caller">The manager that holds it, or a person with a say over that organization.</param>
        /// <param name="id">Id of the finding.</param>
        /// <param name="request">The decision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispute.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the decision or the reason is missing, or a person escalates.</exception>
        /// <exception cref="KeyNotFoundException">No such dispute for the caller.</exception>
        /// <exception cref="UnauthorizedAccessException">It does not wait for the caller.</exception>
        /// <exception cref="DisputeDecidedException">It was already decided.</exception>
        /// <exception cref="InvalidOperationException">It no longer waits here.</exception>
        public async Task<Dispute> DecideAsync(AuthContext caller, string? id, DisputeDecisionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Dispute dispute = await ReadAsync(caller, id, token).ConfigureAwait(false);
            bool run = CallerKinds.IsRun(caller);
            if (run)
            {
                if (dispute.State == DisputeStateEnum.Open && dispute.HolderEmployeeId == null) throw new PersonOnlyException("It waits for a person, and nobody decides for a person.");
                if (dispute.State == DisputeStateEnum.Open && !String.Equals(dispute.HolderEmployeeId, caller.EmployeeId, StringComparison.Ordinal))
                    throw new UnauthorizedAccessException("It does not wait for you. Nobody decides its own dispute.");
            }
            else
            {
                if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a person signed in to Armada can decide a dispute. A token cannot.");
                if (!await _Line.CoversAsync(caller, dispute.TenantId, dispute.UserId, dispute.LineageId, dispute.ExecutiveId, true, token).ConfigureAwait(false))
                    throw new UnauthorizedAccessException("You can read this dispute but not decide it. Its executive's owner, the approvers of the office and the tenant admins can.");
            }

            if (dispute.State != DisputeStateEnum.Open) throw await MovedAsync(caller, dispute.Id, token).ConfigureAwait(false);
            await _Freezes.RequireDeciderOpenAsync(caller, dispute.TenantId, dispute.LineageId, token).ConfigureAwait(false);
            if (request.Decision == null || !Enum.IsDefined(request.Decision.Value)) throw new ArgumentException("decision must be one of " + String.Join(", ", Enum.GetNames<DisputeDecisionEnum>()) + ".");
            if (String.IsNullOrWhiteSpace(request.Reason)) throw new ArgumentException("reason is required. Both employees read it.");
            string reason = request.Reason.Trim();
            if (reason.Length > MaxTextLength) throw new ArgumentException("reason takes at most " + MaxTextLength + " characters.");

            string? from = dispute.HolderEmployeeId;
            if (request.Decision == DisputeDecisionEnum.Escalate)
            {
                if (from == null) throw new ArgumentException("A person cannot pass a dispute on. Choose Uphold, Overrule, AmendPlan or AmendSpecification.");
                Employee? next = await _Line.AboveAsync(dispute.TenantId, from, token).ConfigureAwait(false);
                if (!await MoveUpAsync(dispute, next, reason, token).ConfigureAwait(false)) throw Moved(dispute.Id);
                EscalationTelemetry.CountDispute(nameof(DisputeDecisionEnum.Escalate));
                return dispute;
            }

            string? problem = Outcomes == null ? null : await Outcomes.ProblemWithAsync(dispute, request.Decision.Value, token).ConfigureAwait(false);
            if (problem != null) throw new ArgumentException(problem);
            dispute.State = DisputeStateEnum.Decided;
            dispute.Decision = request.Decision;
            dispute.DecisionReason = reason;
            dispute.DecidedByEmployeeId = run ? caller.EmployeeId : null;
            dispute.DecidedByUserId = run ? null : caller.UserId;
            dispute.DecidedUtc = _UtcNow();
            if (!run) dispute.Level = EscalationLevelEnum.Person;
            if (!await _Database.Disputes.TryUpdateAsync(dispute, from, token).ConfigureAwait(false)) throw await MovedAsync(caller, dispute.Id, token).ConfigureAwait(false);
            EscalationTelemetry.CountDispute(dispute.Decision.Value.ToString());
            _Logging.Info(_Header + "dispute over " + dispute.Id + " decided: " + dispute.Decision);
            Changed(dispute);
            await ApplyAsync(dispute, token).ConfigureAwait(false);
            await TellSideAsync(dispute, dispute.Author.EmployeeId, token).ConfigureAwait(false);
            await TellSideAsync(dispute, dispute.Addressee.EmployeeId, token).ConfigureAwait(false);
            return dispute;
        }

        /// <summary>
        /// Close the dispute of a finding that was settled without a decision.
        /// </summary>
        /// <param name="findingId">Id of the finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when an open dispute was closed.</returns>
        public async Task<bool> CancelAsync(string findingId, CancellationToken token = default)
        {
            Dispute? dispute = await _Database.Disputes.ReadAsync(findingId, token).ConfigureAwait(false);
            if (dispute == null || dispute.State != DisputeStateEnum.Open) return false;
            dispute.State = DisputeStateEnum.Cancelled;
            dispute.DecidedUtc = _UtcNow();
            if (!await _Database.Disputes.TryUpdateAsync(dispute, dispute.HolderEmployeeId, token).ConfigureAwait(false)) return false;
            EscalationTelemetry.CountDispute(nameof(DisputeStateEnum.Cancelled));
            Changed(dispute);
            return true;
        }

        /// <summary>
        /// One page of the disputes the caller may see, newest first. A run sees those its employee argues, holds or decided.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<Dispute>> EnumerateAsync(AuthContext caller, EnumerationQuery query, DisputeCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            criteria ??= new DisputeCriteria();
            if (String.IsNullOrEmpty(caller.EmployeeId)) return _Database.Disputes.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
            criteria.ReaderEmployeeId = caller.EmployeeId;
            return _Database.Disputes.EnumeratePageAsync(query, ScopedEnumerationFilter.ForTenant(caller.TenantId), criteria, token);
        }

        /// <summary>
        /// Read a dispute with both positions.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Id of the finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispute.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such dispute for the caller.</exception>
        public async Task<Dispute> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Dispute? found = String.IsNullOrWhiteSpace(id) ? null : await _Database.Disputes.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            bool visible = found != null && (CallerKinds.IsRun(caller)
                ? String.Equals(caller.TenantId, found.TenantId, StringComparison.Ordinal) && !String.IsNullOrEmpty(caller.EmployeeId)
                    && (caller.EmployeeId == found.HolderEmployeeId || caller.EmployeeId == found.Author.EmployeeId || caller.EmployeeId == found.Addressee.EmployeeId || caller.EmployeeId == found.DecidedByEmployeeId)
                : await _Line.CoversAsync(caller, found.TenantId, found.UserId, found.LineageId, found.ExecutiveId, false, token).ConfigureAwait(false));
            return visible ? found! : throw new KeyNotFoundException("Dispute not found: " + id + ". Its id is the id of the finding.");
        }

        /// <summary>
        /// Pass up what a manager did not decide in time or can no longer decide.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many disputes moved.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int moved = 0;
            foreach (Dispute dispute in await _Database.Disputes.EnumerateOpenAsync(_MaxSweep, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                if (dispute.HolderEmployeeId == null) continue;
                try
                {
                    Employee? holder = await _Database.Employees.ReadAsync(dispute.HolderEmployeeId, token).ConfigureAwait(false);
                    GuardEvent? late = await _Guard.TestServiceTimeAsync(dispute.TenantId, dispute.HolderEmployeeId, dispute.LineageId, dispute.Id, (long)(_UtcNow() - dispute.HeldSinceUtc).TotalMinutes, token).ConfigureAwait(false);
                    if (late == null && ManagerLine.CanHold(holder)) continue;
                    Employee? next = await _Line.AboveAsync(dispute.TenantId, dispute.HolderEmployeeId, token).ConfigureAwait(false);
                    string why = (holder?.Name ?? "The manager") + (late != null ? " did not decide within " + late.Limit + " minutes." : " takes no work any more.");
                    if (!await MoveUpAsync(dispute, next, why, token).ConfigureAwait(false)) continue;
                    EscalationTelemetry.CountDispute(nameof(EscalationStepEnum.TimedOut));
                    moved++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "sweep of the dispute over " + dispute.Id + " failed: " + ex.Message);
                }
            }

            return moved;
        }

        #endregion

        #region Private-Methods

        // The decision stands even when it cannot be carried out now: the sweep tries again.
        private async Task ApplyAsync(Dispute dispute, CancellationToken token)
        {
            if (Outcomes == null) return;
            try
            {
                await Outcomes.ApplyAsync(dispute, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not carry out the decision of " + dispute.Id + " yet: " + ex.Message);
            }
        }

        private async Task<bool> MoveUpAsync(Dispute dispute, Employee? next, string why, CancellationToken token)
        {
            if (Turns == null) next = null;
            string? from = dispute.HolderEmployeeId;
            dispute.HolderEmployeeId = next?.Id;
            dispute.Level = ManagerLine.LevelOf(next);
            dispute.HeldSinceUtc = _UtcNow();
            if (!await _Database.Disputes.TryUpdateAsync(dispute, from, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "dispute over " + dispute.Id + " went from " + from + " to " + (next?.Id ?? "a person"));
            await ArrivedAsync(dispute, next, why, token).ConfigureAwait(false);
            return true;
        }

        private async Task ArrivedAsync(Dispute dispute, Employee? holder, string? why, CancellationToken token)
        {
            Changed(dispute);
            if (holder == null)
            {
                try { OnReachedPerson?.Invoke(dispute); }
                catch (Exception ex) { _Logging.Warn(_Header + "announcing the dispute over " + dispute.Id + " failed: " + ex.Message); }
                return;
            }

            string author = await NameAsync(dispute.Author.EmployeeId, token).ConfigureAwait(false);
            string addressee = await NameAsync(dispute.Addressee.EmployeeId, token).ConfigureAwait(false);
            string body = author + " and " + addressee + " disagree about a finding, and you decide (dispute " + dispute.Id + (dispute.Blocking ? ", it blocks the work" : "") + "): " + dispute.Subject
                + "\n" + author + " raised it: " + dispute.Author.Text + Evidence(dispute.Author)
                + "\n" + addressee + " rejects it: " + dispute.Addressee.Text + Evidence(dispute.Addressee)
                + (why == null ? "" : "\nIt came up to you: " + why)
                + "\nDecide once with decide_dispute, findingId " + dispute.Id + ", a decision (Uphold: the finding stands; Overrule: it does not; AmendPlan or AmendSpecification: that is what is wrong; Escalate: you cannot decide) and a reason. The decision binds both.";
            await FileAsync(dispute, holder, "dispute:" + dispute.Id + ":" + holder.Id, body, token).ConfigureAwait(false);
        }

        private async Task TellSideAsync(Dispute dispute, string? employeeId, CancellationToken token)
        {
            Employee? side = Turns == null || String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            if (!ManagerLine.CanHold(side)) return;
            string by = dispute.DecidedByEmployeeId == null ? "A person" : await NameAsync(dispute.DecidedByEmployeeId, token).ConfigureAwait(false);
            await FileAsync(dispute, side!, "dispute-decided:" + dispute.Id + ":" + side!.Id, by + " decided the dispute over finding " + dispute.Id + " (" + dispute.Subject + "): " + dispute.Decision + ". " + dispute.DecisionReason + " The decision binds you.", token).ConfigureAwait(false);
        }

        private async Task FileAsync(Dispute dispute, Employee to, string key, string body, CancellationToken token)
        {
            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = to.TenantId ?? Constants.DefaultTenantId, EmployeeId = to.Id, SenderEmployeeId = dispute.DecidedByEmployeeId ?? dispute.Author.EmployeeId, SenderUserId = dispute.UserId, LineageId = dispute.LineageId, DedupeKey = key, Body = body
            };
            try
            {
                await Turns!.FileAsync(to, note, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "filing the dispute over " + dispute.Id + " for " + to.Id + " failed: " + ex.Message);
            }
        }

        private async Task<string> NameAsync(string? employeeId, CancellationToken token)
        {
            return (String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false))?.Name ?? "An employee";
        }

        private void Changed(Dispute dispute)
        {
            try { OnChanged?.Invoke(DisputeChange.Of(dispute)); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + dispute.Id + " failed: " + ex.Message); }
        }

        private static DisputePosition Copy(DisputePosition side)
        {
            return new DisputePosition { EmployeeId = side.EmployeeId, Text = Clip(side.Text, MaxTextLength)!, Evidence = Clip(side.Evidence, MaxTextLength) };
        }

        private static string Evidence(DisputePosition side)
        {
            return String.IsNullOrWhiteSpace(side.Evidence) ? "" : " Evidence: " + side.Evidence;
        }

        private static string? Clip(string? text, int max)
        {
            return text == null || text.Length <= max ? text : text.Substring(0, max);
        }

        // A run reads the decision and its reason, because both bind it. A person reads who was faster.
        private async Task<InvalidOperationException> MovedAsync(AuthContext caller, string id, CancellationToken token)
        {
            AlreadyAnsweredDetail? given = await new GivenAnswerReader(_Database).ReadAsync(caller.TenantId, id, token).ConfigureAwait(false);
            if (given == null) return Moved(id);
            if (CallerKinds.IsRun(caller)) return new DisputeDecidedException((await _Database.Disputes.ReadAsync(id, token).ConfigureAwait(false))!);
            given.Code = DisputeDecidedException.ErrorCode;
            return new AlreadyAnsweredException(given, caller.UserId);
        }

        private static InvalidOperationException Moved(string id)
        {
            return new InvalidOperationException("The dispute over " + id + " no longer waits here. Read it again.");
        }

        #endregion
    }
}
