namespace Armada.Core.Services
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
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Consults (AG-7.4): one employee asks another, and a read-only turn of the other answers. The asker's call waits a
    /// short time; an answer that takes longer is told to the asker as a ticket. Every consult has a task (AG-3.4). Thread safe.
    /// </summary>
    public sealed class ConsultService
    {
        #region Public-Members

        /// <summary>
        /// Longest question.
        /// </summary>
        public const int MaxQuestionLength = 8000;

        /// <summary>
        /// Longest answer kept.
        /// </summary>
        public const int MaxAnswerLength = 16000;

        /// <summary>
        /// Most references of one consult.
        /// </summary>
        public const int MaxReferences = 20;

        /// <summary>
        /// Code of a refusal because no captain can run the answerer read-only.
        /// </summary>
        public const string UnsupportedCode = "ConsultUnsupported";

        /// <summary>
        /// What runs the answering turn. Null until the Admiral's turns start, and consults are refused until then.
        /// </summary>
        public IConsultTurns? Answerers { get; set; } = null;

        /// <summary>
        /// Where a ticket is filed, or null.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// How long the asker's call waits, by the runtime of the asker.
        /// </summary>
        public Func<AgentRuntimeEnum?, TimeSpan> Wait
        {
            get => _Wait;
            set => _Wait = value ?? ConsultWaits.For;
        }

        /// <summary>
        /// Called with every consult that was made or changed state, or null.
        /// </summary>
        public Action<ConsultChange>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[ConsultService] ";
        private readonly DatabaseDriver _Database;
        private readonly LineageContext _Lineages;
        private readonly AgentTaskService _Tasks;
        private readonly LoggingModule _Logging;
        private readonly TimeSpan? _TimeLimit;
        private readonly ConcurrentDictionary<string, LiveConsult> _Live = new ConcurrentDictionary<string, LiveConsult>(StringComparer.Ordinal);
        private Func<AgentRuntimeEnum?, TimeSpan> _Wait = ConsultWaits.For;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="lineages">Lineages, with the guards and the freeze gate.</param>
        /// <param name="tasks">Tasks, where every consult has one.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="timeLimit">Time a consult may take, or null for the consult time guard's limit.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConsultService(DatabaseDriver database, LineageContext lineages, AgentTaskService tasks, LoggingModule logging, TimeSpan? timeLimit = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _TimeLimit = timeLimit;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask an employee a question, and wait a short time for the answer.
        /// </summary>
        /// <param name="caller">The run of the asking employee.</param>
        /// <param name="request">Who is asked, and what.</param>
        /// <param name="token">Cancellation token. It ends the wait, not the consult.</param>
        /// <returns>The consult, answered or still running.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">The request is not valid.</exception>
        /// <exception cref="KeyNotFoundException">No such employee.</exception>
        /// <exception cref="FrozenException">A freeze holds the asker, its lineage or the answerer.</exception>
        /// <exception cref="OrganizationRefusedException">No line reaches the employee, or no captain can run it read-only.</exception>
        /// <exception cref="GuardTrippedException">The hop limit, the consult stack or the send rate is reached.</exception>
        public async Task<ConsultAnswer> AskAsync(AuthContext caller, ConsultRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            LiveConsult live;
            try
            {
                live = await StartAsync(caller, request, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is FrozenException || ex is OrganizationRefusedException || ex is GuardTrippedException)
            {
                ConsultTelemetry.Count(ConsultTelemetry.Refused);
                AgentActScope.Refused(ex is FrozenException ? FrozenException.ErrorCode : ex is OrganizationRefusedException refused ? refused.Code : GuardTrippedException.ErrorCode);
                throw;
            }

            TimeSpan wait = _Wait(await RuntimeOfAsync(caller, token).ConfigureAwait(false));
            using CancellationTokenSource over = CancellationTokenSource.CreateLinkedTokenSource(token);
            await Task.WhenAny(live.Work, Task.Delay(wait, over.Token)).ConfigureAwait(false);
            over.Cancel();
            bool ticketed = live.StopWaiting();
            if (ticketed) await _Database.Consults.SetTicketAsync(live.Consult.Id, DateTime.UtcNow, null, CancellationToken.None).ConfigureAwait(false);
            else await live.Work.ConfigureAwait(false);
            Consult consult = await _Database.Consults.ReadAsync(live.Consult.Id, CancellationToken.None).ConfigureAwait(false) ?? live.Consult;
            await NameAsync(new List<Consult> { consult }, CancellationToken.None).ConfigureAwait(false);
            return new ConsultAnswer { Consult = consult, Message = Describe(consult, live.AnswererName, ticketed) };
        }

        /// <summary>
        /// Read a consult.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Consult id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consult.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such consult, or the caller may not see it.</exception>
        public async Task<Consult> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Consult? consult = String.IsNullOrWhiteSpace(id) ? null : await _Database.Consults.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (consult == null || !await OrganizationRecordAccess.CanSeeAsync(_Database, caller, consult.TenantId, consult.AskerUserId, consult.LineageId, e => e == consult.AskerEmployeeId || e == consult.EmployeeId, token).ConfigureAwait(false))
                throw new KeyNotFoundException("Consult not found: " + id + ". List the consults to see their ids.");
            await NameAsync(new List<Consult> { consult }, token).ConfigureAwait(false);
            return consult;
        }

        /// <summary>
        /// One page of the consults the caller may see: an administrator those of the tenant, anyone else those asked for them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<Consult>> EnumerateAsync(AuthContext caller, EnumerationQuery query, ConsultCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            EnumerationResult<Consult> page = await _Database.Consults.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token).ConfigureAwait(false);
            await NameAsync(page.Objects, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Close the consults that a restart of the Admiral cut off, and tell their askers. Call it once at the start.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were closed.</returns>
        public async Task<int> RecoverAsync(CancellationToken token = default)
        {
            int closed = 0;
            foreach (Consult consult in await _Database.Consults.EnumerateUnfinishedAsync(1000, token).ConfigureAwait(false))
            {
                if (_Live.ContainsKey(consult.Id)) continue;
                consult.State = ConsultStateEnum.Failed;
                consult.ErrorText = "The Admiral restarted before the answer came. Ask again if you still need it.";
                if (!await EndAsync(consult, ConsultTelemetry.Failed, token).ConfigureAwait(false)) continue;
                closed++;
                await FileTicketAsync(consult, token).ConfigureAwait(false);
            }

            return closed;
        }

        /// <summary>
        /// Stop a consult that is being answered, and wait until it has ended.
        /// </summary>
        /// <param name="id">Consult id.</param>
        /// <param name="reason">Why, told to the asker.</param>
        /// <param name="token">Stops the waiting, not the consult.</param>
        /// <returns>False when the consult is not being answered here.</returns>
        public async Task<bool> StopAsync(string id, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id) || !_Live.TryGetValue(id, out LiveConsult? live)) return false;
            await live.StopAsync(reason).ConfigureAwait(false);
            await live.Work.WaitAsync(token).ConfigureAwait(false);
            return true;
        }

        #endregion

        #region Private-Methods

        private async Task<LiveConsult> StartAsync(AuthContext caller, ConsultRequest request, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) throw new OrganizationRefusedException("PersonOnly", "consult_employee is for an employee's run. A person sends a message, or talks to the employee.");
            string question = (request.Question ?? String.Empty).Trim();
            if (question.Length == 0) throw new ArgumentException("question is required.");
            if (question.Length > MaxQuestionLength) throw new ArgumentException("question is longer than " + MaxQuestionLength + " characters. Point to files and records with references instead of quoting them.");
            List<string> references = (request.References ?? new List<string>()).Where(r => !String.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (references.Count > MaxReferences || references.Any(r => r.Length > 500)) throw new ArgumentException("references takes at most " + MaxReferences + " entries of at most 500 characters.");

            string tenant = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            ContactLines lines = await ContactLines.ReadAsync(_Database, tenant, token).ConfigureAwait(false);
            Employee asker = lines.ById(caller.EmployeeId) ?? throw new KeyNotFoundException("The employee of this run no longer exists.");
            Employee answerer = lines.Find(caller, request.Employee);
            if (answerer.Id == asker.Id) throw new ArgumentException("You cannot consult yourself.");

            LineagePosition? position = await _Lineages.PositionOfAsync(caller, token).ConfigureAwait(false);
            FreezeHold? hold = await _Lineages.Gate.FindHoldAsync(tenant, asker.Id, position?.LineageId, token).ConfigureAwait(false)
                ?? await _Lineages.Gate.FindHoldAsync(tenant, answerer.Id, null, token).ConfigureAwait(false);
            if (hold != null) throw new FrozenException(hold);
            await lines.RequireAsync(asker, answerer, position?.LineageId, false, token).ConfigureAwait(false);
            if (answerer.Status != EmployeeStatusEnum.Active) throw new ArgumentException(answerer.Name + " is " + answerer.Status + " and takes no consults.");

            Employee? root = await new OrganizationTreeService(_Database).ReadRootAsync(tenant, asker.Id, token).ConfigureAwait(false);
            Consult? parent = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Consults.FindByTurnAsync(caller.TurnId, token).ConfigureAwait(false);
            Consult consult = new Consult
            {
                TenantId = tenant,
                AskerEmployeeId = asker.Id,
                AskerUserId = caller.UserId,
                AskerConversationId = caller.ConversationId,
                AskerTurnId = caller.TurnId,
                AskerMissionId = caller.MissionId,
                QuestionText = question,
                References = references,
                ParentConsultId = parent?.Id,
                Depth = (parent?.Depth ?? 0) + 1,
                Hop = (position?.Hop ?? 0) + 1,
                EmployeeId = answerer.Id,
                RevisionId = answerer.CurrentRevisionId,
                ExecutiveId = root?.Id,
                LineageId = position?.LineageId,
                Duty = answerer.Duties.Count > 0 ? answerer.Duties[0] : null,
                TriggerKind = WorkTriggerKindEnum.Employee
            };

            IConsultTurns answerers = Answerers ?? throw new OrganizationRefusedException(UnsupportedCode, "This server runs no turns, so it takes no consults.");
            string? unsupported = await answerers.FindRefusalAsync(consult, token).ConfigureAwait(false);
            if (unsupported != null) throw new OrganizationRefusedException(UnsupportedCode, answerer.Name + " takes no consults: " + unsupported);

            LoopGuard guard = _Lineages.Guard;
            await guard.CheckHopAsync(tenant, asker.Id, consult.LineageId, consult.Hop, token).ConfigureAwait(false);
            await guard.CheckConsultStackAsync(tenant, asker.Id, consult.LineageId, consult.Depth, await IsInChainAsync(parent, answerer.Id, token).ConfigureAwait(false) ? answerer.Name : null, token).ConfigureAwait(false);
            await guard.CheckSendRateAsync(tenant, asker.Id, consult.LineageId, since => SentSinceAsync(_Database, asker.Id, since, token), token).ConfigureAwait(false);
            await guard.CountExchangeAsync(new GuardExchange { TenantId = tenant, FromEmployeeId = asker.Id, ToEmployeeId = answerer.Id, Subject = "consult:" + ManagerEscalationService.KeyOf(question), LineageId = consult.LineageId }, token).ConfigureAwait(false);

            if (consult.LineageId == null)
            {
                LineageOpening opening = new LineageOpening { TenantId = tenant, RootReference = consult.Id, RootEmployeeId = root?.Id ?? asker.Id };
                if (caller.UserId != null) opening.UserIds.Add(caller.UserId);
                consult.LineageId = (await _Lineages.OpenAsync(opening, token).ConfigureAwait(false)).Id;
            }

            AgentTask task = await _Tasks.RecordConsultAsync(consult, asker.Name, token).ConfigureAwait(false);
            consult.TaskId = task.Id;
            await _Database.Consults.CreateAsync(consult, token).ConfigureAwait(false);
            Changed(consult);
            _Logging.Info(_Header + asker.Id + " consults " + answerer.Id + " (" + consult.Id + ", depth " + consult.Depth + ")");

            LiveConsult live = new LiveConsult(consult, answerer.Name);
            _Live[consult.Id] = live;
            live.Work = Task.Run(() => RunAsync(live, answerers));
            return live;
        }

        internal static async Task<long> SentSinceAsync(DatabaseDriver database, string employeeId, DateTime sinceUtc, CancellationToken token)
        {
            return await database.Consults.CountSinceAsync(employeeId, sinceUtc, token).ConfigureAwait(false) + await database.AgentMessages.CountSinceAsync(employeeId, sinceUtc, token).ConfigureAwait(false);
        }

        // An employee that asked or answers anywhere up the chain waits for this answer already.
        private async Task<bool> IsInChainAsync(Consult? consult, string employeeId, CancellationToken token)
        {
            for (int steps = 0; consult != null && steps < 100; steps++)
            {
                if (consult.AskerEmployeeId == employeeId || consult.EmployeeId == employeeId) return true;
                consult = consult.ParentConsultId == null ? null : await _Database.Consults.ReadAsync(consult.ParentConsultId, token).ConfigureAwait(false);
            }

            return false;
        }

        private async Task<AgentRuntimeEnum?> RuntimeOfAsync(AuthContext caller, CancellationToken token)
        {
            string? captainId = caller.MissionCaptainId;
            if (captainId == null && caller.TurnId != null) captainId = (await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false))?.CaptainId;
            if (captainId == null && caller.MissionId != null) captainId = (await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false))?.CaptainId;
            return captainId == null ? null : (await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false))?.Runtime;
        }

        private async Task RunAsync(LiveConsult live, IConsultTurns answerers)
        {
            Consult consult = live.Consult;
            string outcome = ConsultTelemetry.Failed;
            int? minutes = await MinutesAsync(consult).ConfigureAwait(false);
            TimeSpan? limit = minutes == null ? null : _TimeLimit ?? TimeSpan.FromMinutes(minutes.Value);
            using CancellationTokenSource over = new CancellationTokenSource();
            if (limit != null) over.CancelAfter(limit.Value);
            using CancellationTokenSource ends = CancellationTokenSource.CreateLinkedTokenSource(over.Token, live.Stopped);
            try
            {
                ConsultTurnResult result = await answerers.RunAsync(consult, turn => OnTurnAsync(consult, turn), ends.Token).ConfigureAwait(false);
                consult.LoginId = result.LoginId;
                if (!String.IsNullOrWhiteSpace(result.AnswerText))
                {
                    consult.State = ConsultStateEnum.Answered;
                    consult.AnswerText = Clip(result.AnswerText.Trim(), MaxAnswerLength);
                    outcome = ConsultTelemetry.Answered;
                }
                else
                {
                    consult.State = ConsultStateEnum.Failed;
                    consult.ErrorText = String.IsNullOrWhiteSpace(result.ErrorText) ? "The turn ended without an answer." : Clip(result.ErrorText.Trim(), 2000);
                }
            }
            catch (OperationCanceledException) when (over.IsCancellationRequested)
            {
                consult.State = ConsultStateEnum.Unanswered;
                consult.ErrorText = await TimeTextAsync(consult, minutes ?? 0).ConfigureAwait(false);
                outcome = ConsultTelemetry.TimedOut;
            }
            catch (OperationCanceledException)
            {
                consult.State = ConsultStateEnum.Cancelled;
                consult.ErrorText = live.StopReason ?? "The answering turn was stopped.";
            }
            catch (Exception ex)
            {
                consult.State = ConsultStateEnum.Failed;
                consult.ErrorText = Clip(ex.Message, 2000);
                _Logging.Warn(_Header + "consult " + consult.Id + " failed: " + ex.ToString());
            }

            try
            {
                // Told before the state is stored, so that an asker that reads an ended consult knows whether a ticket follows.
                bool ticket = live.Finish();
                await EndAsync(consult, ticket && outcome == ConsultTelemetry.Answered ? ConsultTelemetry.Ticketed : outcome, CancellationToken.None).ConfigureAwait(false);
                if (ticket) await FileTicketAsync(consult, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not store the end of consult " + consult.Id + ": " + ex.ToString());
            }
            finally
            {
                _Live.TryRemove(consult.Id, out _);
            }
        }

        private async Task OnTurnAsync(Consult consult, Turn? turn)
        {
            if (turn != null) consult.TurnId = turn.Id;
            if ((turn == null || turn.State == TurnStateEnum.Running) && consult.State == ConsultStateEnum.Queued)
            {
                consult.State = ConsultStateEnum.Running;
                consult.StartedUtc = DateTime.UtcNow;
            }

            await _Database.Consults.UpdateAsync(consult).ConfigureAwait(false);
            await _Tasks.SettleConsultAsync(consult).ConfigureAwait(false);
            Changed(consult);
        }

        // A consult always ends, so a limit that cannot be read is the default one.
        private async Task<int?> MinutesAsync(Consult consult)
        {
            try
            {
                return await _Lineages.Guard.ConsultMinutesAsync(consult).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not read the consult time of " + consult.Id + ": " + ex.Message);
                return new GuardSettings().ConsultTime.Limit;
            }
        }

        private async Task<string> TimeTextAsync(Consult consult, int minutes)
        {
            try
            {
                return (await _Lineages.Guard.RecordConsultTimeAsync(consult, minutes).ConfigureAwait(false))?.Detail ?? "No answer came in time.";
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not record the consult time of " + consult.Id + ": " + ex.Message);
                return "No answer came in time.";
            }
        }

        private async Task<bool> EndAsync(Consult consult, string outcome, CancellationToken token)
        {
            consult.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.Consults.UpdateAsync(consult, token).ConfigureAwait(false)) return false;
            ConsultTelemetry.Count(outcome, consult.CompletedUtc - consult.CreatedUtc);
            await LineageTrace.EnsureAsync(_Database, consult.LineageId, token).ConfigureAwait(false);
            LineageTrace.Record(LineageTrace.ConsultSpan, new RunWork { LineageId = consult.LineageId, EmployeeId = consult.EmployeeId, MissionId = consult.AskerMissionId, TurnId = consult.TurnId }, consult.CreatedUtc, consult.CompletedUtc.Value, outcome, "armada.consult.id", consult.Id);
            await _Tasks.SettleConsultAsync(consult, token).ConfigureAwait(false);
            Changed(consult);
            return true;
        }

        // A mission has no inbox: it reads a late answer with get_consult.
        private async Task FileTicketAsync(Consult consult, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null) return;
            try
            {
                Employee? answerer = consult.EmployeeId == null ? null : await _Database.Employees.ReadAsync(consult.EmployeeId, token).ConfigureAwait(false);
                string name = answerer?.Name ?? "The employee";
                EmployeeInboxItem note = new EmployeeInboxItem
                {
                    TenantId = consult.TenantId ?? Constants.DefaultTenantId,
                    EmployeeId = consult.AskerEmployeeId,
                    SenderEmployeeId = consult.EmployeeId,
                    SenderUserId = consult.AskerUserId,
                    LineageId = consult.LineageId,
                    DedupeKey = "consult:" + consult.Id,
                    Body = consult.State == ConsultStateEnum.Answered
                        ? name + " answered your consult " + consult.Id + ":\n" + UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, consult.AnswerText, name)
                        : "Your consult " + consult.Id + " of " + name + " ended " + consult.State + " without an answer: " + consult.ErrorText
                };
                // Stored first: the turn that the ticket starts reads its place in the lineage from it.
                if (!String.IsNullOrEmpty(consult.AskerConversationId) || String.IsNullOrEmpty(consult.AskerMissionId)) await _Database.Consults.SetTicketAsync(consult.Id, null, note.Id, token).ConfigureAwait(false);
                bool told = !String.IsNullOrEmpty(consult.AskerConversationId) && await turns.TellAsync(consult.AskerConversationId, note, token).ConfigureAwait(false);
                if (!told && String.IsNullOrEmpty(consult.AskerMissionId))
                {
                    Employee? asker = await _Database.Employees.ReadAsync(consult.AskerEmployeeId, token).ConfigureAwait(false);
                    if (asker != null && asker.Status == EmployeeStatusEnum.Active && (asker.HasOffice || asker.Duties.Contains(DutyEnum.Manage))) await turns.FileAsync(asker, note, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "ticket of consult " + consult.Id + " failed: " + ex.Message);
            }
        }

        private async Task NameAsync(List<Consult> consults, CancellationToken token)
        {
            Dictionary<string, string?> names = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string id in consults.SelectMany(c => new[] { c.AskerEmployeeId, c.EmployeeId }).Where(i => !String.IsNullOrEmpty(i)).Select(i => i!).Distinct(StringComparer.Ordinal))
                names[id] = (await _Database.Employees.ReadAsync(id, token).ConfigureAwait(false))?.Name;
            foreach (Consult consult in consults)
            {
                consult.AskerName = names.GetValueOrDefault(consult.AskerEmployeeId);
                consult.EmployeeName = consult.EmployeeId == null ? null : names.GetValueOrDefault(consult.EmployeeId);
            }
        }

        private static string Describe(Consult consult, string name, bool ticketed)
        {
            if (consult.State == ConsultStateEnum.Answered) return name + " answered.";
            if (ticketed)
                return name + " has not answered yet. Go on with other work: " + (String.IsNullOrEmpty(consult.AskerMissionId) ? "the answer is told to you when it comes, and " : "") + "get_consult with consultId " + consult.Id + " reads it.";
            return "No answer: " + consult.ErrorText;
        }

        private void Changed(Consult consult)
        {
            try { OnChanged?.Invoke(new ConsultChange { Id = consult.Id, TenantId = consult.TenantId, State = consult.State, AskerEmployeeId = consult.AskerEmployeeId, EmployeeId = consult.EmployeeId, LineageId = consult.LineageId }); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + consult.Id + " failed: " + ex.Message); }
        }

        private static string Clip(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        #endregion
    }
}
