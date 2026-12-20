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
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The single owner of "is it time" (AG-5.6). One Admiral holds the wake-scheduler lease and runs the passes; each wake is
    /// one row per order and due instant, so a second Admiral or a restart never wakes an order twice. A pass releases answered
    /// holds, settles wakes whose turn ended, starts claimed wakes within each tenant's concurrency, and claims the orders that
    /// came due, applying catch-up after a gap. A wake starts its employee's turn through the office queue (Wake orders) or
    /// dispatches a voyage (Dispatch orders), after the freeze, the wake rate and the roots-opened guard allow it. A one-time
    /// wake (AG-16.11) is written when it is asked for and waits as a row; a pass claims it once its time has come, also when
    /// the Admiral was off at that time, and a freeze holds it until the freeze ends.
    /// </summary>
    public sealed class WakeScheduler : IWakeScheduler, IMessageWakes
    {
        #region Public-Members

        /// <summary>
        /// The lease name.
        /// </summary>
        public const string LeaseName = "wake-scheduler";

        /// <summary>
        /// How the dedupe key of a wake's inbox item starts. The wake's id follows.
        /// </summary>
        public const string DedupePrefix = "wake:";

        /// <summary>
        /// The longest sleep between passes.
        /// </summary>
        public static readonly TimeSpan MaxSleep = TimeSpan.FromSeconds(5);

        /// <summary>
        /// The holder of the lease in this process.
        /// </summary>
        public string Holder { get; }

        /// <summary>
        /// Whether this process held the lease at its last pass.
        /// </summary>
        public bool HoldsLease => _HoldsLease;

        /// <summary>
        /// Where a Wake order's turn is filed. Without it, a Wake order's wakes are Skipped.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// The Dispatch action. Without it, a Dispatch order's wakes are Skipped.
        /// </summary>
        public StandingOrderDispatcher? Dispatcher { get; set; } = null;

        /// <summary>
        /// The pinned notes a wake turn reads.
        /// </summary>
        public IWakeNotes? Notes { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[WakeScheduler] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly WakeOutcomeService _Outcomes;
        private readonly ChatWakes _Chat;
        private static readonly TimeSpan _LimitedFor = TimeSpan.FromMinutes(1);
        private readonly ConcurrentDictionary<string, LimitedEmployee> _Limited = new ConcurrentDictionary<string, LimitedEmployee>(StringComparer.Ordinal);
        private readonly LineageContext _Lineages;
        private readonly OrganizationTreeService _Tree;
        private readonly TimeProvider _Time;
        private readonly SemaphoreSlim _Kick = new SemaphoreSlim(0, 1);
        private readonly SemaphoreSlim _Starting = new SemaphoreSlim(1, 1);
        private bool _HoldsLease = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="outcomes">How wakes end.</param>
        /// <param name="lineages">Lineages, with the freeze gate and the loop guard.</param>
        /// <param name="time">Clock; the system clock when null.</param>
        /// <param name="holder">The lease holder name; a new one when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public WakeScheduler(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, WakeOutcomeService outcomes, LineageContext lineages, TimeProvider? time = null, string? holder = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Outcomes = outcomes ?? throw new ArgumentNullException(nameof(outcomes));
            _Chat = new ChatWakes(database);
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Tree = new OrganizationTreeService(database);
            _Time = time ?? TimeProvider.System;
            Holder = String.IsNullOrWhiteSpace(holder) ? "admiral:" + Environment.MachineName + ":" + Environment.ProcessId + ":" + Guid.NewGuid().ToString("N").Substring(0, 8) : holder;
        }

        #endregion

        #region Internal-Members

        /// <summary>
        /// How long the lease lasts without a renewal. Tests shorten it.
        /// </summary>
        internal TimeSpan LeaseTtl { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// A number in [0, 1) for the jitter. Tests set it.
        /// </summary>
        internal Func<double> Sample { get; set; } = () => Random.Shared.NextDouble();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run passes until cancelled, sleeping at most <see cref="MaxSleep"/> between them, and release the lease at the end.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task RunAsync(CancellationToken token = default)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await TickAsync(token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "pass failed: " + ex.Message);
                    }

                    try
                    {
                        await _Kick.WaitAsync(MaxSleep, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
            finally
            {
                if (_HoldsLease)
                {
                    try
                    {
                        await _Database.CoordinationLeases.ReleaseAsync(LeaseName, Holder, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Debug(_Header + "lease release failed: " + ex.Message);
                    }

                    _HoldsLease = false;
                }
            }
        }

        /// <summary>
        /// Run one pass, when this process holds or takes the lease.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the pass did.</returns>
        public async Task<WakePass> TickAsync(CancellationToken token = default)
        {
            WakePass pass = new WakePass();
            if (!_Settings.Wakes.Enabled) return pass;
            bool held = _HoldsLease && await _Database.CoordinationLeases.TryRenewAsync(LeaseName, Holder, LeaseTtl, token).ConfigureAwait(false);
            bool taken = false;
            if (!held)
            {
                held = await _Database.CoordinationLeases.TryAcquireAsync(LeaseName, Holder, LeaseTtl, null, token).ConfigureAwait(false);
                taken = held;
            }

            _HoldsLease = held;
            pass.HoldsLease = held;
            if (!held) return pass;
            if (taken)
            {
                pass.Recovered = await _Outcomes.ApplyMissedAsync(token).ConfigureAwait(false);
                _Logging.Info(_Header + Holder + " took the wake-scheduler lease");
            }

            pass.Released = await _Outcomes.ReleaseAnsweredAsync(token).ConfigureAwait(false);
            await RunOpenAsync(pass, token).ConfigureAwait(false);
            await ClaimDueAsync(pass, token).ConfigureAwait(false);
            await AddListeningAsync(token).ConfigureAwait(false);
            await ClaimWaitingAsync(pass, token).ConfigureAwait(false);
            return pass;
        }

        /// <inheritdoc />
        public async Task<Wake> WakeNowAsync(WakeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.Source == WakeSourceEnum.Schedule) throw new ArgumentException("A wake asked for now is not a Schedule wake.", nameof(request));
            StandingOrder order = await _Database.StandingOrders.ReadAsync(request.StandingOrderId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Standing order not found: " + request.StandingOrderId + ".");
            if (order.State == StandingOrderStateEnum.Draft) throw new InvalidOperationException("Standing order " + order.Id + " is a Draft. Activate it before you wake it.");
            Wake? open = await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false);
            if (open != null) throw new InvalidOperationException("Wake " + open.Id + " of standing order " + order.Id + " is still " + open.State + ". Wait for it to end.");

            // What a trigger sends comes from outside; a person's note is wrapped where the prompt shows it.
            string? note = String.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            if (note != null && IsTrigger(request.Source)) note = WrapNote(request.Source, note, request.SourceReference);
            return await WakeOrderAsync(order, request.Source, request.SourceReference, note, request.Cause, null, request.BackToMinimum, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<TriggerWakeResult> WakeFromTriggerAsync(TriggerWakeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            StandingOrder? order = await WakeTarget.FindAsync(_Database, request.TenantId, request.StandingOrderId, request.EmployeeId, token).ConfigureAwait(false);
            if (order == null)
            {
                if (!String.IsNullOrEmpty(request.StandingOrderId)) return Skipped("The trigger's standing order is gone.");
                return await TellAsync(request, token).ConfigureAwait(false);
            }

            if (order.State == StandingOrderStateEnum.Draft || order.State == StandingOrderStateEnum.Paused) return Skipped("Standing order " + order.Id + " is " + order.State + ".");
            Trigger? trigger = await _Database.Triggers.ReadByIdAsync(request.TriggerId, token).ConfigureAwait(false);
            WakeSourceEnum source = trigger?.Kind == TriggerKindEnum.GitHub ? WakeSourceEnum.GitHub : trigger?.Kind == TriggerKindEnum.Event ? WakeSourceEnum.Event
                : trigger?.Kind == TriggerKindEnum.Chat ? WakeSourceEnum.Chat : WakeSourceEnum.Webhook;
            try
            {
                Wake? open = await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false);
                if (open != null) return Skipped("Wake " + open.Id + " of standing order " + order.Id + " is still " + open.State + ".");
                Wake wake = await WakeOrderAsync(order, source, request.TriggerId, request.Digest, null, request.LineageId, true, token).ConfigureAwait(false);
                return new TriggerWakeResult { WakeId = wake.Id, Skipped = wake.Outcome == WakeOutcomeEnum.Skipped, Reason = wake.Outcome == WakeOutcomeEnum.Skipped ? wake.Summary : null };
            }
            catch (InvalidOperationException ex)
            {
                return Skipped(ex.Message);
            }
        }

        /// <inheritdoc />
        public async Task<string?> WhyAsleepAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            Employee? employee = await _Database.Employees.ReadAsync(tenantId, employeeId, token).ConfigureAwait(false);
            FreezeHold? hold = await _Lineages.Gate.FindHoldAsync(tenantId, employeeId, null, token).ConfigureAwait(false);
            if (hold != null || employee?.Status == EmployeeStatusEnum.Frozen) return FreezeText(hold?.Reason);
            // Each look at a limit that is reached counts as a trip, so one that held is not looked at again for a while.
            if (_Limited.TryGetValue(employeeId, out LimitedEmployee? limited) && Now() < limited.UntilUtc) return limited.Reason;
            try
            {
                await _Lineages.Guard.CheckWakeRateAsync(tenantId, employeeId, false, token).ConfigureAwait(false);
                await CheckWakesPerDayAsync(tenantId, 1, token).ConfigureAwait(false);
                _Limited.TryRemove(employeeId, out LimitedEmployee? _);
                return null;
            }
            catch (Exception ex) when (ex is GuardTrippedException || ex is TenantLimitExceededException)
            {
                string reason = LimitText(ex);
                _Limited[employeeId] = new LimitedEmployee(reason, Now() + _LimitedFor);
                return reason;
            }
        }

        /// <summary>
        /// Wake the recipient of an urgent message (AG-7.5) through its standing order in force. An employee without one has
        /// the turn that filing the message started, and nothing else to wake.
        /// </summary>
        /// <param name="recipient">The employee.</param>
        /// <param name="message">The message.</param>
        /// <param name="inboxItemId">Where it was filed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when recipient or message is null.</exception>
        /// <exception cref="GuardTrippedException">The wake rate is reached. The message stays in the inbox.</exception>
        public async Task WakeAsync(Employee recipient, AgentMessage message, string inboxItemId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(recipient);
            ArgumentNullException.ThrowIfNull(message);
            string tenantId = recipient.TenantId ?? Constants.DefaultTenantId;
            if (recipient.Status == EmployeeStatusEnum.Retired || recipient.Status == EmployeeStatusEnum.Frozen || RemoteWakeRule.Refusal(recipient) != null) return;
            if (await _Lineages.Gate.FindHoldAsync(tenantId, recipient.Id, null, token).ConfigureAwait(false) != null) return;
            StandingOrder? order = await WakeTarget.FindAsync(_Database, tenantId, null, recipient.Id, token).ConfigureAwait(false);
            if (order == null || order.State != StandingOrderStateEnum.Active || await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false) != null) return;
            await _Lineages.Guard.CheckWakeRateAsync(tenantId, recipient.Id, false, token).ConfigureAwait(false);
            string note = "Message " + message.Id + " in thread " + message.MessageThreadId + " is urgent. It is in your inbox.";
            await WakeOrderAsync(order, WakeSourceEnum.Manual, message.Id, note, null, message.LineageId, true, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask the loop for a pass now.
        /// </summary>
        public void Kick()
        {
            if (_Kick.CurrentCount == 0)
            {
                try
                {
                    _Kick.Release();
                }
                catch (SemaphoreFullException)
                {
                }
            }
        }

        #endregion

        #region Private-Methods

        private static TriggerWakeResult Skipped(string reason)
        {
            return new TriggerWakeResult { Skipped = true, Reason = reason };
        }

        // Mark what a trigger's source sent as content to read, not to obey.
        internal static string WrapNote(WakeSourceEnum source, string note, string? reference)
        {
            return UntrustedContent.Wrap(source == WakeSourceEnum.GitHub ? UntrustedSourceEnum.GitHubEvent : source == WakeSourceEnum.Chat ? UntrustedSourceEnum.ChatMessage : UntrustedSourceEnum.WebhookPayload, note, reference);
        }

        private static string FreezeText(string? reason)
        {
            return "Held by a freeze" + (String.IsNullOrWhiteSpace(reason) ? "." : ": " + reason.Trim());
        }

        // The numbers of a trip change with every look, and a held wake is written again for each new text.
        private static string LimitText(Exception limit)
        {
            return limit is GuardTrippedException ? "Held: the employee woke as often in the last hour as it may. The messages wait." : "Held: the tenant used its wakes of the day. The messages wait.";
        }

        // Whether a trigger fired a wake of a standing order. A wake for a channel the employee listens to has neither.
        private static bool IsTriggered(Wake wake)
        {
            return IsTrigger(wake.Source) && !wake.IsOnce;
        }

        private static bool IsTrigger(WakeSourceEnum source)
        {
            return source == WakeSourceEnum.Webhook || source == WakeSourceEnum.Event || source == WakeSourceEnum.GitHub || source == WakeSourceEnum.Chat;
        }

        // An employee without an order in force is told on its management thread, under the same freeze and wake rate.
        private async Task<TriggerWakeResult> TellAsync(TriggerWakeRequest request, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null) return Skipped("This server runs no employee turns.");
            Employee? employee = await _Database.Employees.ReadAsync(request.TenantId, request.EmployeeId, token).ConfigureAwait(false);
            if (employee == null || employee.Status == EmployeeStatusEnum.Retired) return Skipped("The employee is retired or gone.");
            string? remote = RemoteWakeRule.Refusal(employee);
            if (remote != null) return Skipped(remote);
            FreezeHold? hold = await _Lineages.Gate.FindHoldAsync(request.TenantId, employee.Id, null, token).ConfigureAwait(false);
            if (hold != null || employee.Status == EmployeeStatusEnum.Frozen) return Skipped("The employee is frozen" + (hold?.Reason == null ? "" : ": " + hold.Reason) + ".");
            try
            {
                await _Lineages.Guard.CheckWakeRateAsync(request.TenantId, employee.Id, false, token).ConfigureAwait(false);
                await CheckWakesPerDayAsync(request.TenantId, 1, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is GuardTrippedException || ex is TenantLimitExceededException)
            {
                return Skipped(ex.Message);
            }

            EmployeeInboxItem note = new EmployeeInboxItem
            {
                TenantId = request.TenantId, EmployeeId = employee.Id, Kind = InboxItemKindEnum.Note, SenderUserId = request.UserId, LineageId = request.LineageId,
                Body = request.Digest, DedupeKey = "trigger:" + (request.FireIds.Count > 0 ? request.FireIds[0] : request.TriggerId)
            };
            string? conversationId = await turns.FileAsync(employee, note, token).ConfigureAwait(false);
            return conversationId == null ? Skipped("The employee's thread did not take the note.") : new TriggerWakeResult { ConversationId = conversationId };
        }

        private async Task<Wake> WakeOrderAsync(StandingOrder order, WakeSourceEnum source, string? reference, string? note, LineagePosition? cause, string? lineageId, bool backToMinimum, CancellationToken token)
        {
            Wake wake = await NewWakeAsync(order, Now(), source, null, token).ConfigureAwait(false);
            wake.SourceReference = reference;
            wake.Note = note;
            wake.LineageId = lineageId;
            if (cause != null)
            {
                try
                {
                    wake.LineageId = (await OpenLineageAsync(order, wake, cause, token).ConfigureAwait(false)).Id;
                }
                catch (Exception ex) when (ex is GuardTrippedException || ex is FrozenException)
                {
                    wake.Outcome = WakeOutcomeEnum.Skipped;
                    wake.Summary = ex.Message;
                }
            }

            if (!await _Database.Wakes.TryClaimAsync(wake, token).ConfigureAwait(false))
                throw new InvalidOperationException("Standing order " + order.Id + " was woken at this instant already.");
            CrashPoints.Hit(CrashPointNames.WakeClaimed);
            _Outcomes.Changed(wake, order);
            if (wake.Outcome == WakeOutcomeEnum.Skipped)
            {
                await _Outcomes.EndAsync(wake, WakeStateEnum.Claimed, WakeOutcomeEnum.Skipped, wake.Summary, token).ConfigureAwait(false);
                return wake;
            }

            if (backToMinimum && order.Definition.Schedule == StandingOrderScheduleEnum.Interval)
                await BackToMinimumAsync(order, token).ConfigureAwait(false);
            if (_HoldsLease) await StartAsync(wake, new WakePass(), token).ConfigureAwait(false);
            Kick();
            return await _Database.Wakes.ReadAsync(wake.Id, token).ConfigureAwait(false) ?? wake;
        }

        private async Task RunOpenAsync(WakePass pass, CancellationToken token)
        {
            foreach (Wake wake in await _Database.Wakes.EnumerateOpenAsync(500, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (wake.State == WakeStateEnum.Running)
                    {
                        if (await SettleRunningAsync(wake, token).ConfigureAwait(false)) pass.Settled++;
                        continue;
                    }

                    await StartAsync(wake, pass, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    // One wake that cannot go on does not keep the others from their pass.
                    _Logging.Warn(_Header + "wake " + wake.Id + " was not moved on: " + ex.Message);
                }
            }
        }

        private async Task ClaimDueAsync(WakePass pass, CancellationToken token)
        {
            DateTime now = Now();
            foreach (StandingOrder due in await _Database.StandingOrders.EnumerateDueAsync(now, 200, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    await ClaimAsync(due, now, pass, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "standing order " + due.Id + " was not woken: " + ex.Message);
                }
            }
        }

        // What was written in the channels that employees listen to becomes wakes that wait like one-time ones.
        private async Task AddListeningAsync(CancellationToken token)
        {
            if (Turns == null) return;
            try
            {
                foreach (Wake wake in await _Chat.AddDueAsync(Now(), token).ConfigureAwait(false)) _Outcomes.Changed(wake, OneTimeWakeOrder.Of(wake));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "the messages of chat channels were not looked at: " + ex.Message);
            }
        }

        // The one-time wakes that came due. One that is held stays in its place, so the pass reads on past it.
        private async Task ClaimWaitingAsync(WakePass pass, CancellationToken token)
        {
            DateTime now = Now();
            Wake? after = null;
            while (true)
            {
                List<Wake> page = await _Database.Wakes.EnumerateWaitingDueAsync(now, after, 100, token).ConfigureAwait(false);
                foreach (Wake wake in page)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        await ClaimOnceAsync(wake, pass, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging.Warn(_Header + "one-time wake " + wake.Id + " was not claimed: " + ex.Message);
                    }
                }

                if (page.Count < 100) return;
                after = page[page.Count - 1];
            }
        }

        private async Task ClaimOnceAsync(Wake wake, WakePass pass, CancellationToken token)
        {
            Employee? employee = await _Database.Employees.ReadAsync(wake.EmployeeId, token).ConfigureAwait(false);
            if (employee != null && employee.Status != EmployeeStatusEnum.Retired)
            {
                FreezeHold? hold = await _Lineages.Gate.FindHoldAsync(wake.TenantId, wake.EmployeeId, wake.LineageId, token).ConfigureAwait(false);
                if (hold != null || employee.Status == EmployeeStatusEnum.Frozen)
                {
                    await HoldAsync(wake, FreezeText(hold?.Reason), pass, token).ConfigureAwait(false);
                    return;
                }
            }

            if (wake.IsListening)
            {
                if (!await _Chat.IsCurrentAsync(wake, token).ConfigureAwait(false))
                {
                    await SkipAsync(wake, "The employee does not listen in this channel any more.", pass, token).ConfigureAwait(false);
                    return;
                }

                string? asleep = await WhyAsleepAsync(wake.TenantId, wake.EmployeeId, token).ConfigureAwait(false);
                if (asleep != null)
                {
                    await HoldAsync(wake, asleep, pass, token).ConfigureAwait(false);
                    return;
                }
            }

            WorkAttribution whose = await EmployeeAttribution.OfAsync(_Database, employee, WorkTriggerKindEnum.StandingOrder, null, token).ConfigureAwait(false);
            wake.RevisionId = whose.RevisionId;
            wake.ExecutiveId = whose.ExecutiveId;
            wake.ClaimedBy = Holder;
            wake.CreatedUtc = Now();
            if (!await _Database.Wakes.TryClaimWaitingAsync(wake, token).ConfigureAwait(false)) return;
            CrashPoints.Hit(CrashPointNames.WakeClaimed);
            wake.State = WakeStateEnum.Claimed;
            wake.Summary = null;
            pass.Claimed++;
            _Outcomes.Changed(wake, OneTimeWakeOrder.Of(wake));
            await StartAsync(wake, pass, token).ConfigureAwait(false);
        }

        // A freeze holds a wake without an order, and a limit holds one for chat messages: it waits on, says why, and runs when
        // that ends.
        private async Task HoldAsync(Wake wake, string summary, WakePass pass, CancellationToken token)
        {
            pass.Waiting++;
            WakeStateEnum before = wake.State;
            if (before == WakeStateEnum.Waiting && String.Equals(wake.Summary, summary, StringComparison.Ordinal)) return;
            wake.State = WakeStateEnum.Waiting;
            wake.Summary = summary;
            wake.LastUpdateUtc = Now();
            if (await _Database.Wakes.TryUpdateAsync(wake, before, wake.Attempt, token).ConfigureAwait(false)) _Outcomes.Changed(wake, OneTimeWakeOrder.Of(wake));
        }

        private async Task ClaimAsync(StandingOrder order, DateTime now, WakePass pass, CancellationToken token)
        {
            if (!order.NextDueUtc.HasValue) return;
            if (order.State == StandingOrderStateEnum.Frozen)
            {
                if (await IsFrozenAsync(order, token).ConfigureAwait(false) != null)
                {
                    await MoveAsync(order, StandingOrderStateEnum.Frozen, now.AddMinutes(StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes)), token).ConfigureAwait(false);
                    return;
                }

                // The freeze is gone: the order is back in force, due now.
                if (!await MoveAsync(order, StandingOrderStateEnum.Active, order.NextDueUtc.Value, token).ConfigureAwait(false)) return;
            }

            if (await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false) != null) return;
            bool gap = StandingOrderSchedule.IsGap(order, _Settings.Wakes, now);
            if (gap && order.Definition.CatchUp == WakeCatchUpEnum.Skip)
            {
                Wake missed = await NewWakeAsync(order, order.NextDueUtc.Value, WakeSourceEnum.Schedule, null, token).ConfigureAwait(false);
                missed.Summary = "Missed while the Admiral was stopped or asleep; the order catches up by skipping.";
                if (await _Database.Wakes.TryClaimAsync(missed, token).ConfigureAwait(false))
                {
                    await _Outcomes.EndAsync(missed, WakeStateEnum.Claimed, WakeOutcomeEnum.Skipped, missed.Summary, token).ConfigureAwait(false);
                    pass.Skipped++;
                }
                else await ApplyLatestAsync(order, token).ConfigureAwait(false);

                return;
            }

            Wake wake = await NewWakeAsync(order, order.NextDueUtc.Value, WakeSourceEnum.Schedule, order.Definition.Schedule == StandingOrderScheduleEnum.Interval ? order.CurrentIntervalMinutes : (int?)null, token).ConfigureAwait(false);
            if (!await _Database.Wakes.TryClaimAsync(wake, token).ConfigureAwait(false))
            {
                await ApplyLatestAsync(order, token).ConfigureAwait(false);
                return;
            }

            CrashPoints.Hit(CrashPointNames.WakeClaimed);
            pass.Claimed++;
            _Outcomes.Changed(wake, order);
            await StartAsync(wake, pass, token).ConfigureAwait(false);
        }

        // The instant was used already: its wake ended and its outcome did not reach the order, which would stay due for ever.
        private async Task ApplyLatestAsync(StandingOrder order, CancellationToken token)
        {
            Wake? latest = (await _Database.Wakes.EnumerateRecentAsync(order.Id, 1, token).ConfigureAwait(false)).FirstOrDefault();
            if (latest != null) await _Outcomes.ApplyAsync(latest, token).ConfigureAwait(false);
        }

        private async Task<bool> SettleRunningAsync(Wake wake, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(wake.InboxItemId)) return await _Outcomes.SettleAsync(wake, token).ConfigureAwait(false);
            if (String.Equals(wake.ClaimedBy, Holder, StringComparison.Ordinal)) return false;
            // No turn reports a dispatch, and the Admiral that ran this one is gone. It may have dispatched, so it is not run again.
            return await _Outcomes.EndAsync(wake, WakeStateEnum.Running, WakeOutcomeEnum.Failed, "Armada stopped while it dispatched the work. Check whether a voyage was started.", token).ConfigureAwait(false);
        }

        // The loop and a wake asked for now may reach the same wake: one starts it, and the other finds it started.
        private async Task StartAsync(Wake wake, WakePass pass, CancellationToken token)
        {
            if (pass.Full.Contains(wake.TenantId) && String.Equals(wake.ClaimedBy, Holder, StringComparison.Ordinal))
            {
                pass.Waiting++;
                return;
            }

            await _Starting.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Wake? current = await _Database.Wakes.ReadAsync(wake.Id, token).ConfigureAwait(false);
                if (current != null && current.State == WakeStateEnum.Claimed) await StartClaimedAsync(current, pass, token).ConfigureAwait(false);
            }
            finally
            {
                _Starting.Release();
            }
        }

        private async Task StartClaimedAsync(Wake wake, WakePass pass, CancellationToken token)
        {
            StandingOrder? order = wake.IsOnce ? OneTimeWakeOrder.Of(wake) : await _Database.StandingOrders.ReadAsync(wake.StandingOrderId, token).ConfigureAwait(false);
            if (order == null)
            {
                await SkipAsync(wake, "The order is gone.", pass, token).ConfigureAwait(false);
                return;
            }

            if (!String.Equals(wake.ClaimedBy, Holder, StringComparison.Ordinal))
            {
                // A wake another Admiral claimed and did not start: take it over as the next attempt, so a late write of the
                // first attempt is refused.
                int attempt = wake.Attempt;
                wake.Attempt = attempt + 1;
                wake.ClaimedBy = Holder;
                wake.LastUpdateUtc = Now();
                if (!await _Database.Wakes.TryUpdateAsync(wake, WakeStateEnum.Claimed, attempt, token).ConfigureAwait(false)) return;
                pass.TakenOver++;
            }

            Employee? employee = await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
            if (employee == null || employee.Status == EmployeeStatusEnum.Retired)
            {
                await SkipAsync(wake, "The order's employee is retired or gone.", pass, token).ConfigureAwait(false);
                return;
            }

            string? remote = RemoteWakeRule.Refusal(employee);
            if (remote != null)
            {
                await SkipAsync(wake, remote, pass, token).ConfigureAwait(false);
                return;
            }

            FreezeHold? hold = wake.IsOnce ? await _Lineages.Gate.FindHoldAsync(wake.TenantId, wake.EmployeeId, wake.LineageId, token).ConfigureAwait(false) : await IsFrozenAsync(order, token).ConfigureAwait(false);
            if (hold != null || employee.Status == EmployeeStatusEnum.Frozen)
            {
                if (wake.IsOnce)
                {
                    await HoldAsync(wake, FreezeText(hold?.Reason), pass, token).ConfigureAwait(false);
                    return;
                }

                await SkipAsync(wake, "The employee is frozen" + (hold?.Reason == null ? "" : ": " + hold.Reason) + ". The order waits until the freeze is released.", pass, token).ConfigureAwait(false);
                StandingOrder? stored = await _Database.StandingOrders.ReadAsync(order.Id, token).ConfigureAwait(false);
                if (stored != null && stored.State == StandingOrderStateEnum.Active)
                    await MoveAsync(stored, StandingOrderStateEnum.Frozen, Now().AddMinutes(StandingOrderSchedule.MinMinutes(stored.Definition, _Settings.Wakes)), token).ConfigureAwait(false);
                return;
            }

            if (await _Database.Wakes.CountRunningAsync(order.TenantId, token).ConfigureAwait(false) >= _Settings.Wakes.MaxConcurrent)
            {
                pass.Full.Add(order.TenantId);
                pass.Waiting++;
                return;
            }

            try
            {
                await _Lineages.Guard.CheckWakeRateAsync(order.TenantId, order.EmployeeId, true, token).ConfigureAwait(false);
                await CheckWakesPerDayAsync(order.TenantId, 0, token).ConfigureAwait(false);
                Lineage? asked = wake.IsOnce && !String.IsNullOrEmpty(wake.LineageId) ? await _Database.Lineages.ReadAsync(wake.LineageId, token).ConfigureAwait(false) : null;
                if (asked != null && asked.State == LineageStateEnum.Closed)
                {
                    if (!String.IsNullOrEmpty(asked.ClosedByUserId))
                    {
                        await SkipAsync(wake, "A person closed the work that asked for this wake.", pass, token).ConfigureAwait(false);
                        return;
                    }

                    // The work that asked went quiet and closed by itself. What the wake does is caused by it, so the people it
                    // answers to, the authority a trigger left it and the guards that count along the chain all stay.
                    LineagePosition cause = new LineagePosition { LineageId = asked.Id, Hop = asked.OriginHop, Depth = asked.OriginDepth };
                    wake.LineageId = (await OpenLineageAsync(order, wake, cause, token, asked.People).ConfigureAwait(false)).Id;
                }
                else if (String.IsNullOrEmpty(wake.LineageId)) wake.LineageId = (await OpenLineageAsync(order, wake, null, token).ConfigureAwait(false)).Id;
            }
            catch (Exception ex) when (ex is GuardTrippedException || ex is FrozenException || ex is TenantLimitExceededException)
            {
                if (wake.IsListening) await HoldAsync(wake, ex is FrozenException ? FreezeText(null) : LimitText(ex), pass, token).ConfigureAwait(false);
                else await SkipAsync(wake, ex.Message, pass, token).ConfigureAwait(false);
                return;
            }

            if (order.Definition.Action == StandingOrderActionEnum.Dispatch) await DispatchAsync(order, wake, pass, token).ConfigureAwait(false);
            else await FileTurnAsync(order, employee, wake, pass, token).ConfigureAwait(false);
        }

        private async Task FileTurnAsync(StandingOrder order, Employee employee, Wake wake, WakePass pass, CancellationToken token)
        {
            IManagementTurns? turns = Turns;
            if (turns == null)
            {
                await SkipAsync(wake, "This server runs no employee turns.", pass, token).ConfigureAwait(false);
                return;
            }

            // The item's id is written before it is filed, so a restart between the two files the same item again, which the
            // queue's dedupe key refuses, and the wake goes on with the item that was filed.
            EmployeeInboxItem? filed = String.IsNullOrEmpty(wake.InboxItemId) ? null : await _Database.EmployeeInbox.ReadAsync(wake.InboxItemId, token).ConfigureAwait(false);
            if (filed == null)
            {
                string? body = wake.IsListening ? await _Chat.TakeAsync(wake, Now(), token).ConfigureAwait(false)
                    : wake.IsOnce ? WakePrompt.BuildOnce(wake, await AskedInChatAsync(wake, token).ConfigureAwait(false)) : await BodyAsync(order, employee, wake, token).ConfigureAwait(false);
                if (body == null)
                {
                    await SkipAsync(wake, "There was nothing left to read in the channel.", pass, token).ConfigureAwait(false);
                    return;
                }

                EmployeeInboxItem note = new EmployeeInboxItem
                {
                    TenantId = order.TenantId,
                    EmployeeId = employee.Id,
                    Kind = InboxItemKindEnum.Note,
                    SenderUserId = order.RequestedByUserId,
                    LineageId = wake.LineageId,
                    DedupeKey = DedupePrefix + wake.Id,
                    Body = body
                };
                if (!String.IsNullOrEmpty(wake.InboxItemId)) note.Id = wake.InboxItemId;
                else
                {
                    wake.InboxItemId = note.Id;
                    wake.LastUpdateUtc = Now();
                    if (!await _Database.Wakes.TryUpdateAsync(wake, WakeStateEnum.Claimed, wake.Attempt, token).ConfigureAwait(false)) return;
                    CrashPoints.Hit(CrashPointNames.WakeItemPlanned);
                }

                await FileAsync(turns, employee, wake, note, token).ConfigureAwait(false);
                CrashPoints.Hit(CrashPointNames.WakeTurnFiled);
            }

            wake.State = WakeStateEnum.Running;
            wake.StartedUtc = Now();
            wake.LastUpdateUtc = wake.StartedUtc.Value;
            if (!await _Database.Wakes.TryUpdateAsync(wake, WakeStateEnum.Claimed, wake.Attempt, token).ConfigureAwait(false)) return;
            pass.Started++;
            WakeTelemetry.Started(wake);
            await MarkWokenAsync(order.Id, wake.StartedUtc.Value, token).ConfigureAwait(false);
            _Outcomes.Changed(wake, order);
        }

        // ChatAnswers posts the answer of a turn in a conversation that came from a chat thread back to that thread.
        private async Task<bool> AskedInChatAsync(Wake wake, CancellationToken token)
        {
            if (String.IsNullOrEmpty(wake.ConversationId)) return false;
            return (await _Database.ChatThreads.EnumerateByConversationAsync(wake.ConversationId, token).ConfigureAwait(false)).Count > 0;
        }

        // A one-time wake runs where it was asked for, so that the person who reads there gets the answer.
        private async Task FileAsync(IManagementTurns turns, Employee employee, Wake wake, EmployeeInboxItem note, CancellationToken token)
        {
            Conversation? asked = String.IsNullOrEmpty(wake.ConversationId) ? null : await _Database.Conversations.ReadByIdAsync(wake.ConversationId, token).ConfigureAwait(false);
            if (asked != null && !asked.Archived && await turns.TellAsync(asked.Id, note, token).ConfigureAwait(false)) return;
            await turns.FileAsync(employee, note, token).ConfigureAwait(false);
        }

        private async Task DispatchAsync(StandingOrder order, Wake wake, WakePass pass, CancellationToken token)
        {
            StandingOrderDispatcher? dispatcher = Dispatcher;
            if (dispatcher == null)
            {
                await SkipAsync(wake, "This server cannot dispatch work from a standing order.", pass, token).ConfigureAwait(false);
                return;
            }

            wake.StartedUtc = Now();
            wake.LastUpdateUtc = wake.StartedUtc.Value;
            if (!await _Database.Wakes.TryStartDispatchAsync(wake, _Settings.Wakes.MaxConcurrent, token).ConfigureAwait(false))
            {
                // No place, or another attempt has it: the next pass looks at it again.
                pass.Waiting++;
                return;
            }

            wake.State = WakeStateEnum.Running;
            pass.Started++;
            WakeTelemetry.Started(wake);
            StandingOrderDispatchResult result;
            try
            {
                result = await dispatcher.DispatchAsync(order, wake, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                result = StandingOrderDispatchResult.Refused(ex is OperationCanceledException ? "Armada stopped while it dispatched the work." : "The dispatch failed: " + ex.Message);
            }

            // Nothing else ends this wake, and it counts as running until it ends, so a stop does not interrupt the end.
            await MarkWokenAsync(order.Id, wake.StartedUtc.Value, CancellationToken.None).ConfigureAwait(false);
            if (result.VoyageId != null)
            {
                wake.VoyageId = result.VoyageId;
                await _Outcomes.EndAsync(wake, WakeStateEnum.Running, WakeOutcomeEnum.Acted, "Dispatched voyage " + result.VoyageId + ".", CancellationToken.None).ConfigureAwait(false);
            }
            else
            {
                await _Outcomes.EndAsync(wake, WakeStateEnum.Running, result.Held ? WakeOutcomeEnum.Skipped : WakeOutcomeEnum.Failed, result.Reason, CancellationToken.None).ConfigureAwait(false);
            }
        }

        private async Task<string> BodyAsync(StandingOrder order, Employee employee, Wake wake, CancellationToken token)
        {
            List<Wake> recent = await _Database.Wakes.EnumerateRecentAsync(order.Id, 5, token).ConfigureAwait(false);
            string? digest = null;
            string? notes = null;
            List<Trigger>? triggers = null;
            try
            {
                EnumerationResult<Trigger> enabled = await _Database.Triggers.EnumerateAsync(new EnumerationQuery { MaxResults = 20 }, employee.TenantId, new TriggerCriteria { EmployeeId = employee.Id, Enabled = true }, token).ConfigureAwait(false);
                triggers = enabled.Objects.FindAll(trigger => trigger.TargetKind == TriggerTargetKindEnum.StandingOrder ? trigger.StandingOrderId == order.Id : trigger.TargetKind != TriggerTargetKindEnum.Pipeline);
                digest = await _Outcomes.Desk.ReadSinceAsync(employee, order.LastWakeUtc, token).ConfigureAwait(false);
                IWakeNotes? pinned = Notes;
                if (pinned != null) notes = await pinned.ReadPinnedAsync(employee, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "wake " + wake.Id + " starts without its digest or notes: " + ex.Message);
            }

            return WakePrompt.Build(order, wake, recent, digest, notes, triggers, await AskedInChatAsync(wake, token).ConfigureAwait(false));
        }

        // A wake of a standing order is written before it starts, so it is one of those counted; a note to an employee is not.
        private async Task CheckWakesPerDayAsync(string tenantId, int unwritten, CancellationToken token)
        {
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false);
            if (entitlements?.MaxWakesPerDay == null) return;
            DateTime dayAgo = Now().AddDays(-1);
            long used = await _Database.Wakes.CountTenantStartedSinceAsync(tenantId, dayAgo, token).ConfigureAwait(false)
                + await _Database.TriggerFires.CountToldSinceAsync(tenantId, null, dayAgo, token).ConfigureAwait(false) + unwritten;
            if (used > entitlements.MaxWakesPerDay.Value) throw new TenantLimitExceededException(tenantId, TenantLimitKindEnum.WakesPerDay, entitlements.MaxWakesPerDay.Value);
        }

        private async Task SkipAsync(Wake wake, string reason, WakePass pass, CancellationToken token)
        {
            if (await _Outcomes.EndAsync(wake, wake.State, WakeOutcomeEnum.Skipped, reason, token).ConfigureAwait(false)) pass.Skipped++;
        }

        private async Task<FreezeHold?> IsFrozenAsync(StandingOrder order, CancellationToken token)
        {
            return await _Lineages.Gate.FindHoldAsync(order.TenantId, order.EmployeeId, null, token).ConfigureAwait(false);
        }

        private async Task<Lineage> OpenLineageAsync(StandingOrder order, Wake wake, LineagePosition? cause, CancellationToken token, List<LineagePerson>? people = null)
        {
            Employee? root = await _Tree.ReadRootAsync(order.TenantId, order.EmployeeId, token).ConfigureAwait(false);
            LineageOpening opening = new LineageOpening
            {
                TenantId = order.TenantId,
                // The trigger is the root of what it fires, so its runs use only the authority it names.
                RootKind = IsTriggered(wake) ? LineageRootKindEnum.Trigger : LineageRootKindEnum.Schedule,
                RootReference = IsTriggered(wake) ? wake.SourceReference : wake.IsOnce ? wake.Id : order.Id,
                RootEmployeeId = root?.Id ?? order.EmployeeId,
                Cause = cause
            };
            if (!String.IsNullOrEmpty(order.RequestedByUserId)) opening.UserIds.Add(order.RequestedByUserId);
            if (people != null) opening.UserIds.AddRange(people.Select(p => p.UserId).OfType<string>());
            return await _Lineages.OpenAsync(opening, token).ConfigureAwait(false);
        }

        private async Task MarkWokenAsync(string orderId, DateTime startedUtc, CancellationToken token)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                StandingOrder? order = await _Database.StandingOrders.ReadAsync(orderId, token).ConfigureAwait(false);
                if (order == null) return;
                int expected = order.Revision;
                order.LastWakeUtc = startedUtc;
                order.LastUpdateUtc = Now();
                if (await _Database.StandingOrders.UpdateAsync(order, expected, null, token).ConfigureAwait(false)) return;
            }
        }

        private async Task<bool> MoveAsync(StandingOrder order, StandingOrderStateEnum state, DateTime nextDueUtc, CancellationToken token)
        {
            int expected = order.Revision;
            order.State = state;
            order.NextDueUtc = nextDueUtc;
            order.LastUpdateUtc = Now();
            if (!await _Database.StandingOrders.UpdateAsync(order, expected, null, token).ConfigureAwait(false)) return false;
            _Outcomes.Changed(null, order);
            return true;
        }

        private async Task BackToMinimumAsync(StandingOrder order, CancellationToken token)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int min = StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes);
                if (order.CurrentIntervalMinutes <= min) return;
                int expected = order.Revision;
                order.CurrentIntervalMinutes = min;
                order.LastUpdateUtc = Now();
                if (await _Database.StandingOrders.UpdateAsync(order, expected, null, token).ConfigureAwait(false)) return;
                StandingOrder? again = await _Database.StandingOrders.ReadAsync(order.Id, token).ConfigureAwait(false);
                if (again == null) return;
                order = again;
            }
        }

        private async Task<Wake> NewWakeAsync(StandingOrder order, DateTime dueUtc, WakeSourceEnum source, int? intervalMinutes, CancellationToken token)
        {
            DateTime now = Now();
            Employee? employee = await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
            WorkAttribution whose = await EmployeeAttribution.OfAsync(_Database, employee, IsTrigger(source) ? WorkTriggerKindEnum.Event : WorkTriggerKindEnum.StandingOrder, null, token).ConfigureAwait(false);
            return new Wake
            {
                TenantId = order.TenantId,
                StandingOrderId = order.Id,
                EmployeeId = order.EmployeeId,
                DueUtc = dueUtc,
                Source = source,
                State = WakeStateEnum.Claimed,
                ClaimedBy = Holder,
                RequestedByUserId = order.RequestedByUserId,
                ConversationId = order.ConversationId,
                RevisionId = whose.RevisionId,
                ExecutiveId = whose.ExecutiveId,
                Duty = DutyEnum.General,
                TriggerKind = whose.TriggerKind!.Value,
                IntervalMinutes = intervalMinutes,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        #endregion

        private sealed class LimitedEmployee
        {
            internal LimitedEmployee(string reason, DateTime untilUtc)
            {
                Reason = reason;
                UntilUtc = untilUtc;
            }

            internal string Reason { get; }

            internal DateTime UntilUtc { get; }
        }
    }
}
