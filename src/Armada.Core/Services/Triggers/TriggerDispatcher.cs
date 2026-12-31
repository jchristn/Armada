namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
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
    /// Starts what accepted fires ask for (AG-5.7, AG-5.8): a wake of a standing order or an employee, a message to the
    /// executive, or a pipeline run. Fires of one trigger are batched: they wait until the trigger has been quiet for
    /// <see cref="QuietPeriod"/>, or the oldest has waited <see cref="MaxWait"/>, and then start one thing with one digest,
    /// so a hundred deliveries in a minute wake the employee once. Each batch opens one lineage rooted at the trigger, so the
    /// runs it causes use only the authority the trigger names. Thread safe; one Admiral flushes at a time.
    /// </summary>
    public sealed class TriggerDispatcher
    {
        #region Public-Members

        /// <summary>
        /// How long a trigger must be quiet before its waiting fires start.
        /// </summary>
        public static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(10);

        /// <summary>
        /// The longest a fire waits for its batch.
        /// </summary>
        public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(60);

        /// <summary>
        /// The most fires one flush reads.
        /// </summary>
        public const int MaxPerFlush = 2000;

        /// <summary>
        /// Wakes standing orders and employees (AG-5.5), or null; without it an employee is woken by a management turn.
        /// </summary>
        public IWakeScheduler? Wakes { get; set; } = null;

        /// <summary>
        /// Files notes on an employee's management thread and starts its turn, or null.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Creates the voyage of a Pipeline trigger, or null.
        /// </summary>
        public IAdmiralService? Admiral { get; set; } = null;

        /// <summary>
        /// Decides whether the employee may dispatch, or null.
        /// </summary>
        public AuthorityService? Authority { get; set; } = null;

        /// <summary>
        /// Opens the lineage of a batch, or null for none.
        /// </summary>
        public LineageContext? Lineages { get; set; } = null;

        /// <summary>
        /// Called with every fire whose result changed. Null for none.
        /// </summary>
        public Action<TriggerFire>? OnFire { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[TriggerDispatcher] ";
        private const string _LeaseName = "trigger-dispatch";
        private static readonly TimeSpan _LeaseDuration = TimeSpan.FromSeconds(60);
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;
        private readonly LoggingModule? _Logging;
        private readonly string _Holder = Guid.NewGuid().ToString("N");
        private readonly SemaphoreSlim _Flushing = new SemaphoreSlim(1, 1);
        // After each failed start of a trigger's fires, how long until the next; after the last they are Failed.
        private static readonly TimeSpan[] _RetryAfter = { TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(60) };
        private readonly Dictionary<string, StartRetry> _Retries = new Dictionary<string, StartRetry>(StringComparer.Ordinal);
        // Fires whose end could not be stored. Their work runs, so they are written again and never started again.
        private readonly ConcurrentDictionary<string, TriggerFire> _Unsaved = new ConcurrentDictionary<string, TriggerFire>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging, or null.</param>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public TriggerDispatcher(DatabaseDriver database, TimeProvider? time = null, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start every batch that is due. Another Admiral holding the lease does it instead.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of batches started.</returns>
        public async Task<int> FlushDueAsync(CancellationToken token = default)
        {
            if (!await _Flushing.WaitAsync(0, token).ConfigureAwait(false)) return 0;
            try
            {
                bool held = await _Database.CoordinationLeases.TryAcquireAsync(_LeaseName, _Holder, _LeaseDuration, null, token).ConfigureAwait(false)
                    || await _Database.CoordinationLeases.TryRenewAsync(_LeaseName, _Holder, _LeaseDuration, token).ConfigureAwait(false);
                if (!held) return 0;
                DateTime now = _Time.GetUtcNow().UtcDateTime;
                foreach (TriggerFire unsaved in _Unsaved.Values.ToList()) await SaveAsync(unsaved, token).ConfigureAwait(false);
                List<TriggerFire> waiting = (await _Database.TriggerFires.EnumerateWaitingAsync(MaxPerFlush, token).ConfigureAwait(false)).Where(f => !_Unsaved.ContainsKey(f.Id)).ToList();
                int started = 0;
                foreach (IGrouping<string, TriggerFire> group in waiting.GroupBy(f => f.TriggerId, StringComparer.Ordinal))
                {
                    List<TriggerFire> fires = group.OrderBy(f => f.CreatedUtc).ThenBy(f => f.Id, StringComparer.Ordinal).ToList();
                    bool quiet = now - fires[fires.Count - 1].CreatedUtc >= QuietPeriod;
                    bool waitedLongest = now - fires[0].CreatedUtc >= MaxWait;
                    if (!quiet && !waitedLongest) continue;
                    if (_Retries.TryGetValue(group.Key, out StartRetry? retry) && now < retry.NextUtc) continue;
                    try
                    {
                        if (await TargetIsAwakeAsync(group.Key, token).ConfigureAwait(false) || await ChatWaitsAsync(group.Key, token).ConfigureAwait(false)) continue;
                        await StartBatchAsync(group.Key, fires, token).ConfigureAwait(false);
                        _Retries.Remove(group.Key);
                        started++;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging?.Warn(_Header + "starting the fires of " + group.Key + " failed: " + ex.Message);
                        int failures = (retry?.Failures ?? 0) + 1;
                        if (failures <= _RetryAfter.Length)
                        {
                            _Retries[group.Key] = new StartRetry(failures, now + _RetryAfter[failures - 1]);
                            continue;
                        }

                        _Retries.Remove(group.Key);
                        await SettleAsync(fires, TriggerFireResultEnum.Failed, "Starting the work failed: " + ex.Message, null, null, null, token).ConfigureAwait(false);
                    }
                }

                return started;
            }
            finally
            {
                _Flushing.Release();
            }
        }

        /// <summary>
        /// Start one fire now, outside a batch: a test fire a person asked for.
        /// </summary>
        /// <param name="fire">The fire, as recorded.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fire after it started.</returns>
        /// <exception cref="ArgumentNullException">The fire is null.</exception>
        public async Task<TriggerFire> StartNowAsync(TriggerFire fire, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(fire);
            TriggerFire? stored = await _Database.TriggerFires.ReadAsync(fire.TenantId, fire.Id, token).ConfigureAwait(false) ?? fire;
            if (stored.Result != TriggerFireResultEnum.Waiting) return stored;
            await StartBatchAsync(stored.TriggerId, new List<TriggerFire> { stored }, token).ConfigureAwait(false);
            return await _Database.TriggerFires.ReadAsync(fire.TenantId, fire.Id, token).ConfigureAwait(false) ?? stored;
        }

        #endregion

        #region Private-Methods

        // While a wake of the order is open its fires wait and join the next batch, so nothing that arrives meanwhile is lost.
        private async Task<bool> TargetIsAwakeAsync(string triggerId, CancellationToken token)
        {
            if (Wakes == null) return false;
            Trigger? trigger = await _Database.Triggers.ReadByIdAsync(triggerId, token).ConfigureAwait(false);
            if (trigger == null || !trigger.Enabled || String.IsNullOrEmpty(trigger.EmployeeId) || trigger.TargetKind == TriggerTargetKindEnum.Pipeline) return false;
            if (trigger.TargetKind == TriggerTargetKindEnum.IntakeRule && trigger.IntakeAction == TriggerIntakeActionEnum.FileMessage) return false;
            StandingOrder? order = await WakeTarget.FindAsync(_Database, trigger.TenantId, trigger.TargetKind == TriggerTargetKindEnum.StandingOrder ? trigger.StandingOrderId : null, trigger.EmployeeId, token).ConfigureAwait(false);
            return order != null && await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false) != null;
        }

        // What people wrote in a chat waits for an employee that a freeze, a budget or a limit keeps asleep. Nobody sends it again.
        private async Task<bool> ChatWaitsAsync(string triggerId, CancellationToken token)
        {
            if (Wakes == null) return false;
            Trigger? trigger = await _Database.Triggers.ReadByIdAsync(triggerId, token).ConfigureAwait(false);
            if (trigger == null || !trigger.Enabled || trigger.Kind != TriggerKindEnum.Chat) return false;
            return await Wakes.WhyAsleepAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false) != null;
        }

        private async Task StartBatchAsync(string triggerId, List<TriggerFire> fires, CancellationToken token)
        {
            Trigger? trigger = await _Database.Triggers.ReadByIdAsync(triggerId, token).ConfigureAwait(false);
            if (trigger == null || !trigger.Enabled)
            {
                await SettleAsync(fires, TriggerFireResultEnum.Skipped, trigger == null ? "The trigger was deleted before its fires started." : "The trigger was turned off before its fires started.", null, null, null, token).ConfigureAwait(false);
                return;
            }

            Employee? employee = String.IsNullOrEmpty(trigger.EmployeeId) ? null : await _Database.Employees.ReadAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false);
            if (employee == null)
            {
                await SettleAsync(fires, TriggerFireResultEnum.Failed, "The trigger's employee no longer exists.", null, null, null, token).ConfigureAwait(false);
                return;
            }

            string? remote = RemoteWakeRule.Refusal(employee);
            if (remote != null)
            {
                await SettleAsync(fires, TriggerFireResultEnum.Skipped, remote, null, null, null, token).ConfigureAwait(false);
                return;
            }

            Dictionary<string, TriggerDelivery> deliveries = new Dictionary<string, TriggerDelivery>(StringComparer.Ordinal);
            foreach (TriggerFire fire in fires) deliveries[fire.Id] = Reread(trigger, fire);

            Lineage? lineage;
            try
            {
                lineage = await OpenLineageAsync(trigger, employee, deliveries.Values, fires.Select(f => f.TraceParent).LastOrDefault(t => t != null), token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is FrozenException || ex is GuardTrippedException)
            {
                await SettleAsync(fires, TriggerFireResultEnum.Skipped, ex.Message, null, null, null, token).ConfigureAwait(false);
                return;
            }

            string digest = TriggerDigest.Render(trigger, fires, deliveries);
            StartOutcome outcome = trigger.TargetKind == TriggerTargetKindEnum.Pipeline
                ? await DispatchAsync(trigger, employee, fires, deliveries, lineage, token).ConfigureAwait(false)
                : await WakeAsync(trigger, employee, fires, lineage, digest, token).ConfigureAwait(false);
            // The work runs already: fires left waiting by a stop would start it a second time.
            await SettleAsync(fires, outcome.Result, outcome.Message, outcome.Kind, outcome.Id, lineage?.Id, CancellationToken.None).ConfigureAwait(false);
        }

        private async Task<Lineage?> OpenLineageAsync(Trigger trigger, Employee employee, IEnumerable<TriggerDelivery> deliveries, string? traceParent, CancellationToken token)
        {
            if (Lineages == null) return null;
            LineagePosition? cause = null;
            string? causeId = deliveries.Select(d => d.CauseLineageId).FirstOrDefault(c => !String.IsNullOrEmpty(c));
            if (causeId != null)
            {
                Lineage? causing = await _Database.Lineages.ReadAsync(causeId, token).ConfigureAwait(false);
                if (causing != null) cause = new LineagePosition { LineageId = causing.Id, Hop = causing.HighestHop + 1, Depth = causing.GreatestDepth };
            }

            List<string> people = new List<string>();
            if (!String.IsNullOrEmpty(trigger.CreatedByUserId)) people.Add(trigger.CreatedByUserId);
            return await Lineages.OpenAsync(new LineageOpening
            {
                TenantId = trigger.TenantId,
                RootKind = LineageRootKindEnum.Trigger,
                RootReference = trigger.Id,
                RootEmployeeId = employee.Id,
                UserIds = people,
                CallerTraceParent = traceParent,
                Cause = cause
            }, token).ConfigureAwait(false);
        }

        private async Task<StartOutcome> WakeAsync(Trigger trigger, Employee employee, List<TriggerFire> fires, Lineage? lineage, string digest, CancellationToken token)
        {
            bool intakeObjective = trigger.TargetKind == TriggerTargetKindEnum.IntakeRule && trigger.IntakeAction == TriggerIntakeActionEnum.CreateObjective;
            bool message = trigger.TargetKind == TriggerTargetKindEnum.IntakeRule && trigger.IntakeAction == TriggerIntakeActionEnum.FileMessage;
            if (Wakes != null && !message)
            {
                TriggerWakeResult wake = await Wakes.WakeFromTriggerAsync(new TriggerWakeRequest
                {
                    TenantId = trigger.TenantId,
                    StandingOrderId = trigger.TargetKind == TriggerTargetKindEnum.StandingOrder ? trigger.StandingOrderId : null,
                    EmployeeId = employee.Id,
                    TriggerId = trigger.Id,
                    FireIds = fires.Select(f => f.Id).ToList(),
                    LineageId = lineage?.Id,
                    UserId = trigger.CreatedByUserId,
                    Digest = digest
                }, token).ConfigureAwait(false);
                if (wake.Skipped) return new StartOutcome(TriggerFireResultEnum.Skipped, wake.Reason ?? "The wake was skipped.", null, null);
                return new StartOutcome(TriggerFireResultEnum.Started, intakeObjective ? "Objective written; the executive was woken." : "Woken.", intakeObjective ? null : TriggerStartKindEnum.Wake, intakeObjective ? null : wake.WakeId ?? wake.ConversationId);
            }

            if (trigger.TargetKind == TriggerTargetKindEnum.StandingOrder)
                return new StartOutcome(TriggerFireResultEnum.Failed, "No wake scheduler is running to wake the standing order.", null, null);
            if (Turns == null) return new StartOutcome(TriggerFireResultEnum.Failed, "Employees cannot be woken on this Admiral.", null, null);

            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = trigger.TenantId,
                EmployeeId = employee.Id,
                Kind = message ? InboxItemKindEnum.Message : InboxItemKindEnum.Note,
                SenderUserId = trigger.CreatedByUserId,
                LineageId = lineage?.Id,
                Body = digest,
                DedupeKey = "trigger:" + fires[0].Id
            };
            string? conversationId = await Turns.FileAsync(employee, note, token).ConfigureAwait(false);
            if (conversationId == null) return new StartOutcome(TriggerFireResultEnum.Failed, "The employee's thread did not take the note.", null, null);
            if (intakeObjective) return new StartOutcome(TriggerFireResultEnum.Started, "Objective written; the executive was told.", null, null);
            return new StartOutcome(TriggerFireResultEnum.Started, message ? "Message filed." : "Woken.", message ? TriggerStartKindEnum.Message : TriggerStartKindEnum.Wake, conversationId);
        }

        private async Task<StartOutcome> DispatchAsync(Trigger trigger, Employee employee, List<TriggerFire> fires, Dictionary<string, TriggerDelivery> deliveries, Lineage? lineage, CancellationToken token)
        {
            if (Admiral == null) return new StartOutcome(TriggerFireResultEnum.Failed, "Pipelines cannot be dispatched on this Admiral.", null, null);
            UserMaster? user = String.IsNullOrEmpty(trigger.CreatedByUserId) ? null : await _Database.Users.ReadByIdAsync(trigger.CreatedByUserId, token).ConfigureAwait(false);
            if (user == null) return new StartOutcome(TriggerFireResultEnum.Failed, "The person who created the trigger no longer exists.", null, null);

            AuthContext caller = AuthContext.Authenticated(trigger.TenantId, user.Id, false, false, "Trigger", null, user.Email);
            caller.EmployeeId = employee.Id;
            caller.LineageId = lineage?.Id;
            TriggerFire last = fires[fires.Count - 1];
            string title = TriggerDeliveryReader.Clip(trigger.Name + ": " + (deliveries[last.Id].Title ?? deliveries[last.Id].Summary), 200);
            string description = TriggerDigest.Render(trigger, fires, deliveries);
            string? pipelineId = trigger.PipelineId != null && trigger.PipelineId.StartsWith("ppl_", StringComparison.Ordinal) ? trigger.PipelineId : null;
            string? pipelineName = pipelineId == null ? trigger.PipelineId : null;
            string? worker = trigger.WorkEmployeeId;
            DutyEnum? duty = trigger.WorkDuty;
            if (worker != null || duty.HasValue)
            {
                try
                {
                    await DispatchWorker.CheckAsync(_Database, trigger.TenantId, user.Id, employee.Id, worker, duty, token).ConfigureAwait(false);
                }
                catch (ArgumentException ex)
                {
                    return new StartOutcome(TriggerFireResultEnum.Failed, "The work was not dispatched: " + ex.Message, null, null);
                }
            }

            if (Authority != null)
            {
                string json = JsonSerializer.Serialize(new { title, vesselId = trigger.VesselId, pipelineId, pipeline = pipelineName, missions = new[] { new { title, description, employee = worker, duty = duty?.ToString() } } }, _Json);
                AuthorityDecision decision = await Authority.EvaluateAsync(caller, AuthorityAct.ForTool("dispatch", json), token).ConfigureAwait(false);
                if (!decision.IsAllowed) return new StartOutcome(TriggerFireResultEnum.Failed, "The trigger's authority does not cover the dispatch. " + decision.Message, null, null);
                if (decision.ItemIds.Count > 0) AgentActScope.Allowed(decision.ItemIds[0]);
            }

            using IDisposable whose = WorkContext.Push(await EmployeeAttribution.OfAsync(_Database, employee, WorkTriggerKindEnum.Event, lineage?.Id, token).ConfigureAwait(false));
            try
            {
                Voyage voyage = await Admiral.CreateVoyageAsync(caller, new VoyageCreationRequest
                {
                    Title = title,
                    Description = description,
                    VesselId = trigger.VesselId,
                    PipelineId = pipelineId,
                    PipelineName = pipelineName,
                    Missions = new List<MissionDescription> { new MissionDescription { Title = title, Description = description, Employee = worker, Duty = duty } }
                }, token).ConfigureAwait(false);
                return new StartOutcome(TriggerFireResultEnum.Started, "Dispatched.", TriggerStartKindEnum.Voyage, voyage.Id);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return new StartOutcome(ex is FrozenException || ex is GuardTrippedException ? TriggerFireResultEnum.Skipped : TriggerFireResultEnum.Failed, "The work was not dispatched: " + ex.Message, null, null);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                // The voyage may exist, so the dispatch is not tried again.
                _Logging?.Warn(_Header + "dispatching for " + trigger.Id + " failed: " + ex.Message);
                return new StartOutcome(TriggerFireResultEnum.Failed, "Dispatching the work failed. Check whether a voyage was started: " + ex.Message, null, null);
            }
        }

        private async Task SettleAsync(List<TriggerFire> fires, TriggerFireResultEnum result, string message, TriggerStartKindEnum? kind, string? id, string? lineageId, CancellationToken token)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            string batch = fires[0].Id;
            foreach (TriggerFire fire in fires)
            {
                fire.Result = result;
                fire.ResultMessage = TriggerDeliveryReader.Clip(message, 1000);
                if (kind != null)
                {
                    fire.StartedKind = kind;
                    fire.StartedId = id;
                }

                fire.BatchFireId = fires.Count > 1 ? batch : null;
                fire.LineageId = lineageId ?? fire.LineageId;
                fire.DeliveredUtc = now;
                await SaveAsync(fire, token).ConfigureAwait(false);
                try
                {
                    OnFire?.Invoke(fire);
                }
                catch (Exception ex)
                {
                    _Logging?.Warn(_Header + "fire listener failed: " + ex.Message);
                }
            }
        }

        private async Task SaveAsync(TriggerFire fire, CancellationToken token)
        {
            try
            {
                await _Database.TriggerFires.UpdateResultAsync(fire, token).ConfigureAwait(false);
                _Unsaved.TryRemove(fire.Id, out TriggerFire? _);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Unsaved[fire.Id] = fire;
                _Logging?.Warn(_Header + "the end of fire " + fire.Id + " was not stored and is written again at the next pass: " + ex.Message);
            }
        }

        private static TriggerDelivery Reread(Trigger trigger, TriggerFire fire)
        {
            byte[] body = Encoding.UTF8.GetBytes(fire.Payload ?? "");
            if (trigger.Kind == TriggerKindEnum.GitHub) return TriggerDeliveryReader.ReadGitHub(trigger, fire.EventName, body);
            if (trigger.Kind == TriggerKindEnum.Event)
            {
                ArmadaEvent? armadaEvent = null;
                try
                {
                    armadaEvent = JsonSerializer.Deserialize<ArmadaEvent>(body, _Json);
                }
                catch (JsonException)
                {
                    armadaEvent = null;
                }

                if (armadaEvent != null) return TriggerDeliveryReader.ReadEvent(trigger, armadaEvent);
            }

            if (trigger.Kind == TriggerKindEnum.Chat)
            {
                ChatEvent? message = null;
                try
                {
                    message = JsonSerializer.Deserialize<ChatEvent>(body, _Json);
                }
                catch (JsonException)
                {
                    message = null;
                }

                if (message != null) return TriggerDeliveryReader.ReadChat(trigger, message);
            }

            TriggerDelivery delivery = TriggerDeliveryReader.ReadWebhook(body);
            delivery.Summary = fire.Summary ?? delivery.Summary;
            return delivery;
        }

        #endregion

        private sealed class StartRetry
        {
            internal StartRetry(int failures, DateTime nextUtc)
            {
                Failures = failures;
                NextUtc = nextUtc;
            }

            internal int Failures { get; }

            internal DateTime NextUtc { get; }
        }

        private sealed class StartOutcome
        {
            internal StartOutcome(TriggerFireResultEnum result, string message, TriggerStartKindEnum? kind, string? id)
            {
                Result = result;
                Message = message;
                Kind = kind;
                Id = id;
            }

            internal TriggerFireResultEnum Result { get; }

            internal string Message { get; }

            internal TriggerStartKindEnum? Kind { get; }

            internal string? Id { get; }
        }
    }
}
