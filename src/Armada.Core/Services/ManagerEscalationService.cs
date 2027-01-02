namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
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
    /// Escalations (AG-7.7): a question an employee cannot settle goes to its manager, which answers it or passes it up, until
    /// it reaches a person. A manager that does not answer within the service time loses it to the next level. A person is never
    /// timed out and never answered for. Thread safe.
    /// </summary>
    public sealed class ManagerEscalationService : IGuardEscalations, IDependencyQuestions
    {
        #region Public-Members

        /// <summary>
        /// Most options one escalation offers.
        /// </summary>
        public const int MaxOptions = 6;

        /// <summary>
        /// Most history steps a detail lists.
        /// </summary>
        public const int MaxSteps = 100;

        /// <summary>
        /// Longest question, context or answer.
        /// </summary>
        public const int MaxTextLength = 4000;

        /// <summary>
        /// Longest label of an option.
        /// </summary>
        public const int MaxLabelLength = 200;

        /// <summary>
        /// Where notes for the turns of employees are filed. Null until the Admiral's turns start; until then a question goes to
        /// a person.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Carries out the answers to what Armada raised itself, or null.
        /// </summary>
        public IEscalationOutcomes? Outcomes { get; set; } = null;

        /// <summary>
        /// Called after each change, for clients that listen.
        /// </summary>
        public Action<EscalationChange>? OnChanged { get; set; } = null;

        /// <summary>
        /// Called when an escalation reaches a person.
        /// </summary>
        public Action<Escalation>? OnReachedPerson { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[ManagerEscalationService] ";
        private const string _FindingKey = "finding:";
        private const string _DependencyKey = "dependency:";
        internal const string StartWithout = "Start it without the change";
        internal const string AmendOnceMore = "Amend the plan once more";
        internal const string KeepPlan = "Keep the plan";
        private const int _MaxSweep = 500;
        private readonly DatabaseDriver _Database;
        private readonly IMissionWaiting? _Waiting;
        private readonly LoopGuard _Guard;
        private readonly IFreezeGate _Freezes;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _UtcNow;
        private readonly ManagerLine _Line;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="waiting">Parks and resumes missions. Null lets a blocking mission go on.</param>
        /// <param name="guard">The guards: repeats, service time and re-escalation.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="utcNow">The time, which a test moves; null for the clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, guard or logging is null.</exception>
        public ManagerEscalationService(DatabaseDriver database, IMissionWaiting? waiting, LoopGuard guard, LoggingModule logging, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Waiting = waiting;
            _Freezes = new FreezeGate(database);
            _Guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            _Line = new ManagerLine(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Raise a question to the manager of the calling employee. The same question that is still open is returned instead of
        /// asked twice. A mission that raises a blocking one ends its run and waits.
        /// </summary>
        /// <param name="caller">The run.</param>
        /// <param name="request">The question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalation, new or already open.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the question or its options cannot be used, or are in another language than their reader's.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not the run of an employee.</exception>
        public async Task<Escalation> RaiseAsync(AuthContext caller, EscalateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrEmpty(caller.EmployeeId)) throw new UnauthorizedAccessException("escalate is for an employee's run. A person decides, or asks an executive.");
            Employee employee = await _Database.Employees.ReadAsync(caller.EmployeeId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("The employee of this run no longer exists.");
            string question = Required(request.Question, "question");
            List<EscalationOption> options = CheckOptions(request.Options, request.Recommendation);
            Mission? mission = String.IsNullOrEmpty(caller.MissionId) ? null : await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
            string? tenantId = mission?.TenantId ?? caller.TenantId ?? employee.TenantId;
            string? lineageId = caller.LineageId ?? mission?.LineageId;
            string key = KeyOf(question);

            List<Escalation> same = await _Database.Escalations.EnumerateSameAsync(tenantId, employee.Id, lineageId, mission?.Id, key, token).ConfigureAwait(false);
            Escalation? open = same.FirstOrDefault(e => e.State == EscalationStateEnum.Open);
            if (open != null && await _Guard.TestAsync(new GuardCheck
                {
                    Guard = GuardEnum.RepeatEscalation, TenantId = tenantId, EmployeeId = employee.Id, LineageId = lineageId, Subject = open.Id, Used = same.Count(e => e.State == EscalationStateEnum.Open) + 1, OncePerSinceUtc = open.CreatedUtc
                }, token).ConfigureAwait(false) != null)
            {
                if (request.Blocking && open.Blocking && mission != null && mission.Id == open.MissionId) StartParking(open);
                return open;
            }

            List<Escalation> answered = same.Where(e => e.State == EscalationStateEnum.Answered).ToList();
            EscalationStepEnum first = EscalationStepEnum.Raised;
            Employee? holder;
            if (answered.Count == 0)
            {
                holder = await _Line.FirstAsync(tenantId, employee.Id, lineageId, token).ConfigureAwait(false);
            }
            else
            {
                Escalation last = answered[0];
                bool skip = await _Guard.TestAsync(new GuardCheck
                {
                    Guard = GuardEnum.ReEscalation, TenantId = tenantId, EmployeeId = employee.Id, OtherEmployeeId = last.AnsweredByEmployeeId, LineageId = lineageId, Subject = last.Id, Used = answered.Count
                }, token).ConfigureAwait(false) != null;
                first = skip ? EscalationStepEnum.SkippedLevel : EscalationStepEnum.RaisedAgain;
                Employee? before = String.IsNullOrEmpty(last.AnsweredByEmployeeId) ? null : await _Database.Employees.ReadAsync(last.AnsweredByEmployeeId, token).ConfigureAwait(false);
                holder = before == null ? null : skip || !ManagerLine.CanHold(before) ? await _Line.AboveAsync(tenantId, before.Id, token).ConfigureAwait(false) : before;
            }

            if (Turns == null) holder = null;
            string? executiveId = await _Line.ExecutiveAsync(tenantId, employee.Id, lineageId, token).ConfigureAwait(false);
            string? userId = mission?.UserId ?? caller.UserId;
            if (holder == null) await _Line.CheckLanguageAsync(userId, lineageId, executiveId, request.Language, token).ConfigureAwait(false);

            Lineage? lineage = String.IsNullOrEmpty(lineageId) ? null : await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            DateTime now = _UtcNow();
            Escalation escalation = new Escalation
            {
                TenantId = tenantId,
                Question = question,
                Context = Optional(request.Context, "context"),
                Options = options,
                Recommendation = request.Recommendation,
                Severity = Enum.IsDefined(request.Severity) ? request.Severity : EscalationSeverityEnum.Normal,
                Blocking = request.Blocking,
                Language = Localization.PersonLocale.Resolve(request.Language) ?? Localization.PersonLocale.Default,
                Level = ManagerLine.LevelOf(holder),
                HolderEmployeeId = holder?.Id,
                HeldSinceUtc = now,
                MissionId = mission?.Id,
                VoyageId = mission?.VoyageId,
                ConversationId = caller.ConversationId,
                TurnId = caller.TurnId,
                UserId = userId,
                QuestionKey = key,
                EmployeeId = employee.Id,
                RevisionId = mission?.RevisionId ?? turn?.RevisionId ?? employee.CurrentRevisionId,
                ExecutiveId = executiveId,
                LineageId = lineageId,
                ObjectiveId = lineage?.RootKind == LineageRootKindEnum.Objective ? lineage.RootReference : null,
                Duty = mission?.Duty ?? DutyEnum.General,
                TriggerKind = WorkTriggerKindEnum.Employee,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            await _Database.Escalations.CreateAsync(escalation, new EscalationStep { Step = first, ByEmployeeId = employee.Id, ToEmployeeId = holder?.Id, CreatedUtc = now }, token).ConfigureAwait(false);
            _Logging.Info(_Header + employee.Id + " raised " + escalation.Id + " to " + (holder?.Id ?? "a person"));
            EscalationTelemetry.Count(escalation.Blocking, escalation.Level, first);
            await ArrivedAsync(escalation, employee, holder, null, token).ConfigureAwait(false);
            if (escalation.Blocking) StartParking(escalation);
            return escalation;
        }

        /// <summary>
        /// Answer an escalation. The manager that holds it answers from its run. A person answers one that reached a person, and
        /// may answer one a manager still holds when the person has a say over that organization.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Escalation id.</param>
        /// <param name="request">The answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when neither an option nor an answer is given, or the option does not exist.</exception>
        /// <exception cref="KeyNotFoundException">No such escalation for the caller.</exception>
        /// <exception cref="UnauthorizedAccessException">It does not wait for the caller.</exception>
        /// <exception cref="FrozenException">A freeze holds the manager or the work.</exception>
        /// <exception cref="InvalidOperationException">It no longer waits.</exception>
        public async Task<Escalation> AnswerAsync(AuthContext caller, string? id, EscalationAnswerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Escalation escalation = await ReadHeldAsync(caller, id, token).ConfigureAwait(false);
            string? text = Optional(request.Answer, "answer");
            if (request.Option == null && text == null) throw new ArgumentException("Choose an option by its number, or write an answer.");
            if (request.Option != null && (request.Option < 1 || request.Option > escalation.Options.Count))
                throw new ArgumentException(escalation.Options.Count == 0 ? "This question offers no options. Write an answer." : "option must be 1 to " + escalation.Options.Count + ".");

            string? holder = escalation.HolderEmployeeId;
            bool run = CallerKinds.IsRun(caller);
            escalation.State = EscalationStateEnum.Answered;
            escalation.AnswerOption = request.Option;
            escalation.AnswerText = text;
            escalation.AnsweredByEmployeeId = run ? caller.EmployeeId : null;
            escalation.AnsweredByUserId = run ? null : caller.UserId;
            escalation.AnsweredUtc = _UtcNow();
            if (!run) escalation.Level = EscalationLevelEnum.Person;
            EscalationStep step = new EscalationStep { Step = EscalationStepEnum.Answered, ByEmployeeId = escalation.AnsweredByEmployeeId, ByUserId = escalation.AnsweredByUserId, ToEmployeeId = escalation.EmployeeId, Text = AnswerOf(escalation), CreatedUtc = escalation.AnsweredUtc.Value };
            if (!await _Database.Escalations.TryUpdateAsync(escalation, holder, step, token).ConfigureAwait(false)) throw await MovedAsync(caller, escalation.Id, token).ConfigureAwait(false);
            EscalationTelemetry.Count(escalation.Blocking, escalation.Level, EscalationStepEnum.Answered);
            await TraceAsync(escalation, token).ConfigureAwait(false);
            EscalationTelemetry.Answered(escalation.Blocking, escalation.Level, escalation.AnsweredUtc.Value - escalation.CreatedUtc);
            _Logging.Info(_Header + escalation.Id + " answered by " + (escalation.AnsweredByEmployeeId ?? escalation.AnsweredByUserId));
            Changed(escalation);
            if (!String.IsNullOrEmpty(escalation.LineageId)) await _Guard.RecordAnswerAsync(escalation.TenantId, escalation.LineageId, escalation.QuestionKey, token).ConfigureAwait(false);
            await CarryOutAsync(escalation, token).ConfigureAwait(false);
            await DeliverAnswerAsync(escalation, token).ConfigureAwait(false);
            return escalation;
        }

        /// <summary>
        /// Pass an escalation up. Above the root stands a person, who cannot pass it on.
        /// </summary>
        /// <param name="caller">The manager that holds it, or a person with a say over that organization.</param>
        /// <param name="id">Escalation id.</param>
        /// <param name="request">Why, and the question rewritten for its next reader if need be.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no reason is given, or the question is in another language than its reader's.</exception>
        /// <exception cref="KeyNotFoundException">No such escalation for the caller.</exception>
        /// <exception cref="UnauthorizedAccessException">It does not wait for the caller.</exception>
        /// <exception cref="FrozenException">A freeze holds the manager or the work.</exception>
        /// <exception cref="InvalidOperationException">It no longer waits, or it already waits for a person.</exception>
        public async Task<Escalation> PassUpAsync(AuthContext caller, string? id, EscalationPassUpRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Escalation escalation = await ReadHeldAsync(caller, id, token).ConfigureAwait(false);
            if (escalation.HolderEmployeeId == null) throw new InvalidOperationException("It already waits for a person. There is nobody above to pass it to: answer it.");
            string reason = Required(request.Reason, "reason");
            if (!String.IsNullOrWhiteSpace(request.Question)) escalation.Question = Required(request.Question, "question");
            if (request.Options != null)
            {
                escalation.Options = CheckOptions(request.Options, request.Recommendation);
                escalation.Recommendation = request.Recommendation;
            }
            else if (request.Recommendation != null)
            {
                CheckOptions(escalation.Options, request.Recommendation);
                escalation.Recommendation = request.Recommendation;
            }

            if (!String.IsNullOrWhiteSpace(request.Language)) escalation.Language = Localization.PersonLocale.Resolve(request.Language) ?? escalation.Language;
            Employee? next = await _Line.AboveAsync(escalation.TenantId, escalation.HolderEmployeeId, token).ConfigureAwait(false);
            if (next == null) await _Line.CheckLanguageAsync(escalation.UserId, escalation.LineageId, escalation.ExecutiveId, escalation.Language, token).ConfigureAwait(false);
            EscalationStep step = new EscalationStep { Step = EscalationStepEnum.PassedUp, ByEmployeeId = CallerKinds.IsRun(caller) ? caller.EmployeeId : null, ByUserId = CallerKinds.IsRun(caller) ? null : caller.UserId, Text = reason };
            if (!await MoveUpAsync(escalation, next, step, token).ConfigureAwait(false)) throw Moved(escalation.Id);
            return escalation;
        }

        /// <summary>
        /// One page of the escalations the caller may see, newest first. A run sees those its employee raised, holds or answered.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<Escalation>> EnumerateAsync(AuthContext caller, EnumerationQuery query, EscalationCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            criteria ??= new EscalationCriteria();
            if (String.IsNullOrEmpty(caller.EmployeeId)) return _Database.Escalations.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
            criteria.ReaderEmployeeId = caller.EmployeeId;
            return _Database.Escalations.EnumeratePageAsync(query, ScopedEnumerationFilter.ForTenant(caller.TenantId), criteria, token);
        }

        /// <summary>
        /// An escalation with its history.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Escalation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such escalation for the caller.</exception>
        public async Task<EscalationDetail> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            Escalation escalation = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            return new EscalationDetail { Escalation = escalation, Steps = await _Database.Escalations.EnumerateStepsAsync(escalation.Id, MaxSteps, token).ConfigureAwait(false) };
        }

        /// <summary>
        /// Pass up what a manager did not answer in time or can no longer answer, cancel what nobody waits for any more, and
        /// start the missions again whose answer came while they were being stopped or while no Admiral ran.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many escalations and missions changed.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int changed = 0;
            List<Escalation> open = await _Database.Escalations.EnumerateOpenAsync(_MaxSweep, token).ConfigureAwait(false);
            int left = open.Count;
            foreach (Escalation escalation in open)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (await IsOverAsync(escalation, token).ConfigureAwait(false))
                    {
                        if (await CancelAsync(escalation, token).ConfigureAwait(false)) { changed++; left--; }
                        continue;
                    }

                    if (escalation.HolderEmployeeId == null) continue;
                    Employee? holder = await _Database.Employees.ReadAsync(escalation.HolderEmployeeId, token).ConfigureAwait(false);
                    GuardEvent? late = await _Guard.TestServiceTimeAsync(escalation.TenantId, escalation.HolderEmployeeId, escalation.LineageId, escalation.Id, (long)(_UtcNow() - escalation.HeldSinceUtc).TotalMinutes, token).ConfigureAwait(false);
                    if (late == null && ManagerLine.CanHold(holder)) continue;
                    Employee? next = await _Line.AboveAsync(escalation.TenantId, escalation.HolderEmployeeId, token).ConfigureAwait(false);
                    string why = late != null ? (holder?.Name ?? "The manager") + " did not answer within " + late.Limit + " minutes." : (holder?.Name ?? "The manager") + " takes no work any more.";
                    if (await MoveUpAsync(escalation, next, new EscalationStep { Step = EscalationStepEnum.TimedOut, ByEmployeeId = holder?.Id, Text = why }, token).ConfigureAwait(false)) changed++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "sweep of " + escalation.Id + " failed: " + ex.Message);
                }
            }

            EscalationTelemetry.SetOpen(left);
            foreach (Mission mission in await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.AwaitingAnswer, token).ConfigureAwait(false))
            {
                try
                {
                    if (await ResumeAsync(mission.Id, token).ConfigureAwait(false)) changed++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "starting mission " + mission.Id + " again failed: " + ex.Message);
                }
            }

            return changed;
        }

        /// <summary>
        /// The answer of an escalation in words: the option chosen and what was written.
        /// </summary>
        /// <param name="escalation">Escalation.</param>
        /// <returns>The answer, empty while it is open.</returns>
        /// <exception cref="ArgumentNullException">Thrown when escalation is null.</exception>
        public static string AnswerOf(Escalation escalation)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            string choice = escalation.AnswerOption is int number && number >= 1 && number <= escalation.Options.Count ? "Option " + number + ", " + escalation.Options[number - 1].Label + "." : String.Empty;
            return (choice + " " + escalation.AnswerText).Trim();
        }

        /// <summary>
        /// Ask the common manager of the employees in a trip, or a person when there is none, what becomes of the work a guard
        /// stopped. One that is open about the same trip is returned.
        /// </summary>
        /// <param name="trip">The trip.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Id of the escalation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when trip is null.</exception>
        public async Task<string?> RaiseAsync(GuardEvent trip, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trip);
            string about = trip.Guard + " " + trip.Subject;
            Employee? employee = String.IsNullOrEmpty(trip.EmployeeId) ? null : await _Database.Employees.ReadAsync(trip.EmployeeId, token).ConfigureAwait(false);
            return await RaiseOwnAsync(new Escalation
            {
                TenantId = trip.TenantId,
                Question = Clip("The guard " + trip.Guard + " stopped work" + (employee == null ? "" : " of " + employee.Name) + ". " + trip.Detail + " What should happen now?", MaxTextLength),
                Context = String.IsNullOrEmpty(trip.Subject) ? null : "It is about " + trip.Subject + ".",
                QuestionKey = KeyOf("guard " + about),
                LineageId = trip.LineageId
            }, employee, trip.OtherEmployeeId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask the common manager of a finding's author and its addressee, or a person when there is none, what becomes of a
        /// plan that nobody amends any more. One that is open about the same finding is returned.
        /// </summary>
        /// <param name="finding">The finding about the plan.</param>
        /// <param name="reason">Why no further amendment is made.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Id of the escalation.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public async Task<string> RaiseAsync(Finding finding, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            Employee? planner = String.IsNullOrEmpty(finding.AddresseeEmployeeId) ? null : await _Database.Employees.ReadAsync(finding.AddresseeEmployeeId, token).ConfigureAwait(false);
            List<EscalationOption> options = new List<EscalationOption>
            {
                new EscalationOption { Label = AmendOnceMore, Detail = "The planner gets another run for this finding." },
                // A finding that a manager upheld must be fixed, so the plan cannot stay as it is.
                finding.DisputeUpheld == true ? new EscalationOption { Label = "Leave the slices waiting", Detail = "Nothing changes until somebody answers the finding." }
                    : new EscalationOption { Label = KeepPlan, Detail = "The finding is rejected and the slices it held go on." }
            };
            return await RaiseOwnAsync(new Escalation
            {
                TenantId = finding.TenantId,
                Question = Clip("A finding says the plan is wrong, and slices wait for an answer. " + reason + " What should happen now?", MaxTextLength),
                Context = Clip("Finding " + finding.Id + (finding.AuthorEmployeeName == null ? "" : " by " + finding.AuthorEmployeeName) + ": " + finding.Scenario, MaxTextLength),
                Options = options,
                QuestionKey = QuestionKeyOf(finding),
                LineageId = finding.LineageId,
                VoyageId = finding.VoyageId,
                UserId = finding.AuthorUserId
            }, planner, finding.AuthorEmployeeId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">waiting is null.</exception>
        public async Task<bool> MayStartWithoutAsync(Mission waiting, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(waiting);
            string key = _DependencyKey + waiting.DependsOnMissionId;
            Escalation? asked = (await _Database.Escalations.EnumerateByMissionAsync(waiting.Id, token).ConfigureAwait(false))
                .FirstOrDefault(e => e.QuestionKey == key && e.State != EscalationStateEnum.Cancelled);
            if (asked != null)
                return asked.State == EscalationStateEnum.Answered && asked.AnswerOption is int number && number >= 1 && number <= asked.Options.Count && asked.Options[number - 1].Label == StartWithout;

            // No employee asks and none holds it: whether the work makes sense without the change is for a person to say.
            await RaiseOwnAsync(new Escalation
            {
                TenantId = waiting.TenantId,
                Question = Clip("Mission '" + waiting.Title + "' waits for a change that will not land. " + reason + " May it start without that change?", MaxTextLength),
                Context = "To get the change after all, restart the mission it waits for. To give this one up, cancel it.",
                Options = new List<EscalationOption>
                {
                    new EscalationOption { Label = StartWithout, Detail = "It no longer depends on the other mission and starts from the current target branch." },
                    new EscalationOption { Label = "Keep it waiting", Detail = "It stays pending until the other mission lands." }
                },
                QuestionKey = key,
                LineageId = waiting.LineageId,
                MissionId = waiting.Id,
                VoyageId = waiting.VoyageId,
                UserId = waiting.UserId
            }, null, null, token).ConfigureAwait(false);
            return false;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// End the run of a mission that waits for the answer, and start it again when the answer came meanwhile.
        /// </summary>
        internal async Task<bool> ParkAsync(Escalation escalation, CancellationToken token = default)
        {
            if (_Waiting == null || escalation.MissionId == null) return false;
            bool parked = await _Waiting.ParkAsync(escalation.MissionId, MissionStatusEnum.AwaitingAnswer, escalation.Id, "the answer to " + escalation.Id, token).ConfigureAwait(false);
            if (parked) await ResumeAsync(escalation.MissionId, token).ConfigureAwait(false);
            return parked;
        }

        #endregion

        #region Private-Methods

        // The tool call that raised it returns first, so the run knows why it ends.
        private void StartParking(Escalation escalation)
        {
            if (_Waiting == null || escalation.MissionId == null) return;
            _ = Task.Run(async () =>
            {
                try { await ParkAsync(escalation).ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "could not park mission " + escalation.MissionId + " on " + escalation.Id + ": " + ex.Message); }
            });
        }

        private async Task<bool> ResumeAsync(string missionId, CancellationToken token)
        {
            if (_Waiting == null) return false;
            // A review that waits for the decision of a dispute asked nothing. DecidedReviewResumption starts it when that is decided.
            if (DisputeWaits.IsDispute(await _Database.MissionWaits.ReadAsync(missionId, token).ConfigureAwait(false))) return false;
            List<Escalation> raised = await _Database.Escalations.EnumerateByMissionAsync(missionId, token).ConfigureAwait(false);
            if (raised.Any(e => e.State == EscalationStateEnum.Open && e.Blocking)) return false;
            string note = "Your previous run ended while it waited for an answer. Its committed work is on this branch; continue from it rather than starting over.";
            foreach (Escalation escalation in raised.Where(e => e.State == EscalationStateEnum.Answered && !IsDependencyQuestion(e)).OrderBy(e => e.CreatedUtc))
                note += "\n- You asked (" + escalation.Id + "): " + escalation.Question + "\n  " + await AnsweredByAsync(escalation, token).ConfigureAwait(false) + " answered: " + AnswerOf(escalation);
            return await _Waiting.ResumeAsync(missionId, MissionStatusEnum.AwaitingAnswer, note, token).ConfigureAwait(false);
        }

        private async Task<bool> MoveUpAsync(Escalation escalation, Employee? next, EscalationStep step, CancellationToken token)
        {
            if (Turns == null) next = null;
            string? from = escalation.HolderEmployeeId;
            EscalationLevelEnum level = escalation.Level;
            escalation.HolderEmployeeId = next?.Id;
            escalation.Level = ManagerLine.LevelOf(next);
            escalation.HeldSinceUtc = _UtcNow();
            step.ToEmployeeId = next?.Id;
            step.CreatedUtc = escalation.HeldSinceUtc;
            if (!await _Database.Escalations.TryUpdateAsync(escalation, from, step, token).ConfigureAwait(false)) return false;
            EscalationTelemetry.Count(escalation.Blocking, level, step.Step);
            _Logging.Info(_Header + escalation.Id + " went from " + from + " to " + (next?.Id ?? "a person") + " (" + step.Step + ")");
            Employee? raiser = escalation.EmployeeId == null ? null : await _Database.Employees.ReadAsync(escalation.EmployeeId, token).ConfigureAwait(false);
            await ArrivedAsync(escalation, raiser, next, step.Text, token).ConfigureAwait(false);
            return true;
        }

        private async Task ArrivedAsync(Escalation escalation, Employee? raiser, Employee? holder, string? why, CancellationToken token)
        {
            Changed(escalation);
            if (holder == null)
            {
                try { OnReachedPerson?.Invoke(escalation); }
                catch (Exception ex) { _Logging.Warn(_Header + "announcing " + escalation.Id + " failed: " + ex.Message); }
                return;
            }

            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = holder.TenantId ?? Constants.DefaultTenantId, EmployeeId = holder.Id, SenderEmployeeId = escalation.EmployeeId, SenderUserId = escalation.UserId, LineageId = escalation.LineageId,
                DedupeKey = "escalation:" + escalation.Id + ":" + holder.Id, Body = NoteOf(escalation, raiser?.Name ?? "An employee", why)
            };
            try
            {
                await Turns!.FileAsync(holder, note, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                // The service time passes it up when nobody reads it.
                _Logging.Warn(_Header + "filing " + escalation.Id + " for " + holder.Id + " failed: " + ex.Message);
            }
        }

        private static string NoteOf(Escalation escalation, string from, string? why)
        {
            StringBuilder text = new StringBuilder(from).Append(" cannot settle a question and asks you (escalation ").Append(escalation.Id).Append(", ").Append(escalation.Severity).Append(escalation.Blocking ? ", its work waits for the answer): " : "): ").Append(escalation.Question);
            if (escalation.Context != null) text.Append("\nContext: ").Append(escalation.Context);
            for (int i = 0; i < escalation.Options.Count; i++)
            {
                EscalationOption option = escalation.Options[i];
                text.Append("\n").Append(i + 1).Append(". ").Append(option.Label).Append(option.Detail == null ? "" : ": " + option.Detail).Append(escalation.Recommendation == i + 1 ? " (recommended)" : "");
            }

            if (why != null) text.Append("\nIt came up to you: ").Append(why);
            return text.Append("\nIf your authority covers it, answer with answer_escalation, escalationId ").Append(escalation.Id).Append(" and an option number or an answer. If not, pass it up with passUp true and a reason, also when only the owner can know the answer. A question in your reply reaches nobody, and it waits until you use the tool.").ToString();
        }

        private async Task<string> RaiseOwnAsync(Escalation escalation, Employee? employee, string? otherEmployeeId, CancellationToken token)
        {
            Escalation? open = employee == null ? null
                : (await _Database.Escalations.EnumerateSameAsync(escalation.TenantId, employee.Id, escalation.LineageId, null, escalation.QuestionKey, token).ConfigureAwait(false)).FirstOrDefault(e => e.State == EscalationStateEnum.Open);
            if (open != null) return open.Id;
            Employee? holder = Turns == null || employee == null ? null
                : String.IsNullOrEmpty(otherEmployeeId) || otherEmployeeId == employee.Id ? await _Line.FirstAsync(escalation.TenantId, employee.Id, escalation.LineageId, token).ConfigureAwait(false)
                : await _Line.CommonAsync(escalation.TenantId, employee.Id, otherEmployeeId, escalation.LineageId, token).ConfigureAwait(false);
            Lineage? lineage = String.IsNullOrEmpty(escalation.LineageId) ? null : await _Database.Lineages.ReadAsync(escalation.LineageId, token).ConfigureAwait(false);
            DateTime now = _UtcNow();
            escalation.Severity = EscalationSeverityEnum.High;
            escalation.Level = ManagerLine.LevelOf(holder);
            escalation.HolderEmployeeId = holder?.Id;
            escalation.HeldSinceUtc = now;
            escalation.UserId ??= lineage?.People.FirstOrDefault()?.UserId;
            escalation.EmployeeId = employee?.Id;
            escalation.RevisionId = employee?.CurrentRevisionId;
            escalation.ExecutiveId = await _Line.ExecutiveAsync(escalation.TenantId, employee?.Id, escalation.LineageId, token).ConfigureAwait(false);
            escalation.ObjectiveId = lineage?.RootKind == LineageRootKindEnum.Objective ? lineage.RootReference : null;
            escalation.TriggerKind = WorkTriggerKindEnum.Employee;
            escalation.CreatedUtc = now;
            escalation.LastUpdateUtc = now;
            await _Database.Escalations.CreateAsync(escalation, new EscalationStep { Step = EscalationStepEnum.Raised, ByEmployeeId = employee?.Id, ToEmployeeId = holder?.Id, CreatedUtc = now }, token).ConfigureAwait(false);
            _Logging.Info(_Header + "Armada raised " + escalation.Id + " to " + (holder?.Id ?? "a person"));
            EscalationTelemetry.Count(false, escalation.Level, EscalationStepEnum.Raised);
            await ArrivedAsync(escalation, employee, holder, null, token).ConfigureAwait(false);
            return escalation.Id;
        }

        private async Task CarryOutAsync(Escalation escalation, CancellationToken token)
        {
            if (Outcomes == null) return;
            try
            {
                await Outcomes.AnsweredAsync(escalation, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not carry out the answer to " + escalation.Id + ": " + ex.Message);
            }
        }

        private async Task DeliverAnswerAsync(Escalation escalation, CancellationToken token)
        {
            try
            {
                if (escalation.MissionId != null)
                {
                    await ResumeAsync(escalation.MissionId, token).ConfigureAwait(false);
                    return;
                }

                IManagementTurns? turns = Turns;
                if (turns == null || escalation.EmployeeId == null) return;
                EmployeeInboxItem note = new EmployeeInboxItem
                {
                    TenantId = escalation.TenantId ?? Constants.DefaultTenantId, EmployeeId = escalation.EmployeeId, SenderEmployeeId = escalation.AnsweredByEmployeeId, SenderUserId = escalation.AnsweredByUserId ?? escalation.UserId, LineageId = escalation.LineageId,
                    DedupeKey = "escalation-answer:" + escalation.Id,
                    Body = "You asked (escalation " + escalation.Id + "): " + escalation.Question + "\n" + await AnsweredByAsync(escalation, token).ConfigureAwait(false) + " answered: " + AnswerOf(escalation)
                };
                if (!String.IsNullOrEmpty(escalation.ConversationId) && await turns.TellAsync(escalation.ConversationId, note, token).ConfigureAwait(false)) return;
                Employee? raiser = await _Database.Employees.ReadAsync(escalation.EmployeeId, token).ConfigureAwait(false);
                if (ManagerLine.CanHold(raiser)) await turns.FileAsync(raiser!, note, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                // The answer is stored. The sweep starts a waiting mission with it.
                _Logging.Warn(_Header + "delivering the answer to " + escalation.Id + " failed: " + ex.Message);
            }
        }

        private async Task<string> AnsweredByAsync(Escalation escalation, CancellationToken token)
        {
            if (escalation.AnsweredByEmployeeId == null) return "A person";
            return (await _Database.Employees.ReadAsync(escalation.AnsweredByEmployeeId, token).ConfigureAwait(false))?.Name ?? "Your manager";
        }

        private async Task<bool> IsOverAsync(Escalation escalation, CancellationToken token)
        {
            if (escalation.MissionId == null) return false;
            Mission? mission = await _Database.Missions.ReadAsync(escalation.MissionId, token).ConfigureAwait(false);
            if (mission == null || mission.Status == MissionStatusEnum.Cancelled) return true;
            if (IsDependencyQuestion(escalation)) return mission.Status != MissionStatusEnum.Pending || escalation.QuestionKey != _DependencyKey + mission.DependsOnMissionId;
            return escalation.Blocking && MissionStateMachine.IsTerminal(mission.Status);
        }

        private async Task<bool> CancelAsync(Escalation escalation, CancellationToken token)
        {
            escalation.State = EscalationStateEnum.Cancelled;
            escalation.AnsweredUtc = _UtcNow();
            EscalationStep step = new EscalationStep { Step = EscalationStepEnum.Cancelled, Text = IsDependencyQuestion(escalation) ? "The mission no longer waits." : "The mission that asked has ended.", CreatedUtc = escalation.AnsweredUtc.Value };
            if (!await _Database.Escalations.TryUpdateAsync(escalation, escalation.HolderEmployeeId, step, token).ConfigureAwait(false)) return false;
            EscalationTelemetry.Count(escalation.Blocking, escalation.Level, EscalationStepEnum.Cancelled);
            await TraceAsync(escalation, token).ConfigureAwait(false);
            Changed(escalation);
            return true;
        }

        private static bool IsDependencyQuestion(Escalation escalation)
        {
            return escalation.QuestionKey != null && escalation.QuestionKey.StartsWith(_DependencyKey, StringComparison.Ordinal);
        }

        // Written when the wait is over, because an answer can take days.
        private async Task TraceAsync(Escalation escalation, CancellationToken token)
        {
            await LineageTrace.EnsureAsync(_Database, escalation.LineageId, token).ConfigureAwait(false);
            LineageTrace.Record(LineageTrace.EscalationSpan, new RunWork { LineageId = escalation.LineageId, EmployeeId = escalation.EmployeeId, MissionId = escalation.MissionId, TurnId = escalation.TurnId }, escalation.CreatedUtc,
                escalation.AnsweredUtc ?? _UtcNow(), TelemetryLabel.Name(escalation.State), "armada.escalation.id", escalation.Id);
        }

        private async Task<Escalation> ReadVisibleAsync(AuthContext caller, string? id, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Escalation? found = String.IsNullOrWhiteSpace(id) ? null : await _Database.Escalations.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            bool visible = found != null && (CallerKinds.IsRun(caller)
                ? String.Equals(caller.TenantId, found.TenantId, StringComparison.Ordinal) && !String.IsNullOrEmpty(caller.EmployeeId)
                    && (caller.EmployeeId == found.EmployeeId || caller.EmployeeId == found.HolderEmployeeId || caller.EmployeeId == found.AnsweredByEmployeeId)
                : await _Line.CoversAsync(caller, found.TenantId, found.UserId, found.LineageId, found.ExecutiveId, false, token).ConfigureAwait(false));
            return visible ? found! : throw new KeyNotFoundException("Escalation not found: " + id + ". List the escalations to see their ids.");
        }

        private async Task<Escalation> ReadHeldAsync(AuthContext caller, string? id, CancellationToken token)
        {
            Escalation escalation = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            if (CallerKinds.IsRun(caller))
            {
                if (escalation.HolderEmployeeId == null) throw new PersonOnlyException("It waits for a person, and nobody answers for a person.");
                if (!String.Equals(escalation.HolderEmployeeId, caller.EmployeeId, StringComparison.Ordinal)) throw new UnauthorizedAccessException("It does not wait for you. Answers only go down: the manager that holds it answers.");
            }
            else
            {
                if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a person signed in to Armada can answer an escalation. A token cannot.");
                if (!await _Line.CoversAsync(caller, escalation.TenantId, escalation.UserId, escalation.LineageId, escalation.ExecutiveId, true, token).ConfigureAwait(false))
                    throw new UnauthorizedAccessException("You can read this escalation but not answer it. Its executive's owner, the approvers of the office and the tenant admins can.");
            }

            if (escalation.State != EscalationStateEnum.Open) throw await MovedAsync(caller, escalation.Id, token).ConfigureAwait(false);
            await _Freezes.RequireDeciderOpenAsync(caller, escalation.TenantId, escalation.LineageId, token).ConfigureAwait(false);
            return escalation;
        }

        private void Changed(Escalation escalation)
        {
            try { OnChanged?.Invoke(EscalationChange.Of(escalation)); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + escalation.Id + " failed: " + ex.Message); }
        }

        // A second answer is told who answered first, so that a person on a slower device knows what became of it.
        private async Task<InvalidOperationException> MovedAsync(AuthContext caller, string id, CancellationToken token)
        {
            AlreadyAnsweredDetail? given = await new GivenAnswerReader(_Database).ReadAsync(caller.TenantId, id, token).ConfigureAwait(false);
            return given == null ? Moved(id) : new AlreadyAnsweredException(given, caller.UserId);
        }

        private static InvalidOperationException Moved(string id)
        {
            return new InvalidOperationException("Escalation " + id + " no longer waits here: it was answered, passed up or cancelled meanwhile. Read it again.");
        }

        private static List<EscalationOption> CheckOptions(List<EscalationOption>? options, int? recommendation)
        {
            List<EscalationOption> checkedOptions = new List<EscalationOption>();
            foreach (EscalationOption option in options ?? new List<EscalationOption>())
            {
                if (option == null || String.IsNullOrWhiteSpace(option.Label)) throw new ArgumentException("Every option needs a label.");
                if (option.Label.Trim().Length > MaxLabelLength) throw new ArgumentException("The label of an option takes at most " + MaxLabelLength + " characters. Put the rest in its detail.");
                checkedOptions.Add(new EscalationOption { Label = option.Label.Trim(), Detail = Optional(option.Detail, "detail") });
            }

            if (checkedOptions.Count > MaxOptions) throw new ArgumentException("An escalation offers at most " + MaxOptions + " options.");
            if (checkedOptions.Count == 1) throw new ArgumentException("One option is no choice. Offer two to " + MaxOptions + ", or none for an open question.");
            if (checkedOptions.Count == 0 && recommendation != null) throw new ArgumentException("recommendation is the number of an option, and there are none.");
            if (checkedOptions.Count > 0 && (recommendation == null || recommendation < 1 || recommendation > checkedOptions.Count)) throw new ArgumentException("recommendation is required with options: the number of the one you recommend, 1 to " + checkedOptions.Count + ".");
            return checkedOptions;
        }

        private static string Clip(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }

        private static string Required(string? text, string name)
        {
            return Optional(text, name) ?? throw new ArgumentException(name + " is required.");
        }

        private static string? Optional(string? text, string name)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string trimmed = text.Trim();
            return trimmed.Length <= MaxTextLength ? trimmed : throw new ArgumentException(name + " takes at most " + MaxTextLength + " characters.");
        }

        // What makes it the same question: its words, in any case and with any punctuation.
        /// <summary>
        /// The question key of the escalation about a finding.
        /// </summary>
        internal static string QuestionKeyOf(Finding finding)
        {
            return _FindingKey + finding.Id;
        }

        /// <summary>
        /// The finding an escalation is about, or null.
        /// </summary>
        internal static string? FindingIdOf(Escalation escalation)
        {
            return escalation.QuestionKey != null && escalation.QuestionKey.StartsWith(_FindingKey, StringComparison.Ordinal) ? escalation.QuestionKey.Substring(_FindingKey.Length) : null;
        }

        internal static string KeyOf(string question)
        {
            string words = String.Join(' ', new string(question.ToLowerInvariant().Select(c => Char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(words.Length == 0 ? question : words))).ToLowerInvariant();
        }

        #endregion
    }
}
