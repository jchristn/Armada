namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The single owner of the guards. It counts, compares with the limit that <see cref="GuardPolicy"/> says is in force, writes
    /// every trip to guard_events with the acts that led to it, and takes the action of the guard's row in
    /// <see cref="GuardDecisionTable"/>. A guard applies where an executive runs the work or an employee handed it on, and never to
    /// work that a person dispatched directly. Releasing a freeze that a guard placed grants that guard one more allowance on the
    /// same scope, or the limit the person gave.
    /// </summary>
    public sealed class LoopGuard
    {
        private const int _MaxRootsPerSweep = 500;

        /// <summary>
        /// The stored turns that count as work.
        /// </summary>
        public ILineageTurns Turns { get; set; } = new NoLineageTurns();

        /// <summary>
        /// Which limits are in force.
        /// </summary>
        public GuardPolicy Policy { get; }

        /// <summary>
        /// Who hears of a trip that escalates, or null until the escalation service is there.
        /// </summary>
        public IGuardEscalations? Escalations { get; set; } = null;

        /// <summary>
        /// Who holds a thread that a guard stopped, or null until the message service is there.
        /// </summary>
        public IGuardThreads? Threads { get; set; } = null;

        // A count and the act that it allows are one step: two acts at once would otherwise both see room for the last one.
        internal BlackBoxEntryLocks Acts { get; } = new BlackBoxEntryLocks();

        // Counters that nothing touched for this long belong to work that is over.
        private static readonly TimeSpan _CounterAge = TimeSpan.FromDays(60);

        internal DateTime Now => _UtcNow();

        private static readonly string[] _AgeSettings = { "lineageAge", "objectiveAge" };

        /// <summary>
        /// Measures the budgets that people set.
        /// </summary>
        public BudgetMeter Meter { get; }

        private static readonly TimeSpan _BetweenBudgetSweeps = TimeSpan.FromMinutes(1);
        private readonly string _Header = "[LoopGuard] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly FreezeRegistry _Freezes;
        private readonly Func<DateTime> _UtcNow;
        private DateTime _NextBudgetSweepUtc = DateTime.MinValue;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings with the limits.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="freezes">Where a freeze is placed.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LoopGuard(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, FreezeRegistry freezes, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Policy = new GuardPolicy(database, settings ?? throw new ArgumentNullException(nameof(settings)));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Freezes = freezes ?? throw new ArgumentNullException(nameof(freezes));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            Meter = new BudgetMeter(database, _UtcNow);
        }

        /// <summary>
        /// Refuse a lineage that an organization opens by itself when it opened its limit today.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootEmployeeId">The executive of the organization.</param>
        /// <param name="causedByLineageId">The lineage whose run opens it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The limit is reached.</exception>
        public async Task CheckRootsOpenedAsync(string? tenantId, string rootEmployeeId, string? causedByLineageId, CancellationToken token = default)
        {
            GuardLimitSettings guard = (await Policy.EffectiveAsync(tenantId, rootEmployeeId, null, token).ConfigureAwait(false)).RootsOpened;
            if (!guard.Enabled) return;
            DateTime today = _UtcNow().Date;
            long used = await _Database.Lineages.CountOpenedAsync(tenantId, rootEmployeeId, today, token).ConfigureAwait(false);
            if (used < guard.Limit) return;
            GuardEvent trip = new GuardEvent
            {
                TenantId = tenantId, Guard = GuardEnum.RootsOpened, Action = GuardDecisionTable.For(GuardEnum.RootsOpened).Action, LineageId = causedByLineageId, EmployeeId = rootEmployeeId,
                Limit = guard.Limit, Used = used, CreatedUtc = _UtcNow(),
                Detail = "The organization opened " + used + " lineages by itself today and its limit is " + guard.Limit + ". It opens no more until the day ends (UTC)."
            };
            // The first refusal of the day is the trip; the others repeat it.
            if (!await _Database.GuardEvents.ExistsSinceAsync(GuardEnum.RootsOpened, rootEmployeeId, today, null, token).ConfigureAwait(false)) await WriteAsync(trip, token).ConfigureAwait(false);
            throw new GuardTrippedException(trip);
        }

        /// <summary>
        /// Refuse a wake of an employee that has woken as often as the wake rate allows in the last hour, over all of its
        /// standing orders and triggers. Each refused wake is counted, and the first of an hour is the trip a person reads.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee to wake.</param>
        /// <param name="written">Whether the wake being started is a row already, as a standing order's is; a trigger that only tells an employee writes none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The employee woke its limit in the last hour.</exception>
        public async Task CheckWakeRateAsync(string? tenantId, string employeeId, bool written, CancellationToken token = default)
        {
            if (!(await Policy.EffectiveAsync(tenantId, employeeId, null, token).ConfigureAwait(false)).WakeRate.Enabled) return;
            DateTime hourAgo = _UtcNow().AddHours(-1);
            // With the wake being started, whether or not it is one of the rows counted.
            long used = await _Database.Wakes.CountStartedSinceAsync(employeeId, hourAgo, token).ConfigureAwait(false)
                + await _Database.TriggerFires.CountToldSinceAsync(tenantId ?? Constants.DefaultTenantId, employeeId, hourAgo, token).ConfigureAwait(false) + (written ? 0 : 1);
            GuardEvent? trip = await TestAsync(new GuardCheck
            {
                Guard = GuardEnum.WakeRate, TenantId = tenantId, EmployeeId = employeeId, Used = used, OncePerSinceUtc = hourAgo,
                Detail = "The employee woke " + (used - 1) + " times in the last hour, which is its limit. This wake is skipped; the next one runs when the hour allows it."
            }, token).ConfigureAwait(false);
            if (trip != null) throw new GuardTrippedException(trip);
        }

        /// <summary>
        /// Refuse an assignment nested deeper than the delegation depth allows. Every refusal is a trip: each is one act an
        /// employee tried, and a person reads them in the lineage.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that assigns.</param>
        /// <param name="lineageId">The lineage of the run that assigns, or null.</param>
        /// <param name="depth">Depth the new assignment would have: one for an assignment made outside any other.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The depth is over the limit.</exception>
        public async Task CheckDelegationDepthAsync(string? tenantId, string employeeId, string? lineageId, int depth, CancellationToken token = default)
        {
            await EnforceAsync(new GuardCheck { Guard = GuardEnum.DelegationDepth, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, Used = depth }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a hand from one agent to another that goes past the hop limit, counted from the root of the chain.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that hands the work on, or that would take it from a peer; null for neither.</param>
        /// <param name="lineageId">The lineage.</param>
        /// <param name="hop">Hop the work would have.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The hop is over the limit.</exception>
        public Task CheckHopAsync(string? tenantId, string? employeeId, string? lineageId, int hop, CancellationToken token = default)
        {
            return EnforceAsync(new GuardCheck { Guard = GuardEnum.HopLimit, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, Used = hop }, token);
        }

        /// <summary>
        /// Refuse a consult nested deeper than the consult stack allows, or one that asks an employee that is already waiting
        /// for an answer in the same chain.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that asks.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="depth">Depth the consult would have, from 1.</param>
        /// <param name="repeated">Name of the employee that would appear twice, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The chain is too deep or closes on itself.</exception>
        public Task CheckConsultStackAsync(string? tenantId, string employeeId, string? lineageId, int depth, string? repeated, CancellationToken token = default)
        {
            return EnforceAsync(new GuardCheck
            {
                Guard = GuardEnum.ConsultStack, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, Used = depth, Always = repeated != null,
                Detail = repeated != null ? repeated + " already takes part in this chain of consults, so asking it again would wait on itself." : null
            }, token);
        }

        /// <summary>
        /// Refuse a message to a thread that is full, which closes the thread.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that sends, or null for a person.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="threadId">The thread.</param>
        /// <param name="used">Messages the thread would hold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The thread is full.</exception>
        public Task CheckThreadSizeAsync(string? tenantId, string? employeeId, string? lineageId, string threadId, int used, CancellationToken token = default)
        {
            return EnforceAsync(new GuardCheck
            {
                Guard = GuardEnum.ThreadSize, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, ThreadId = threadId, Subject = threadId, Used = used,
                Detail = "The thread holds " + (used - 1) + " messages, which is its limit, and is now closed."
            }, token);
        }

        /// <summary>
        /// Refuse a message or a consult of an employee that sent its limit in the last minute. The refusals of one minute are one
        /// trip.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that sends.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="count">Reads how many it sent since a time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">count is null.</exception>
        /// <exception cref="GuardTrippedException">The limit is reached.</exception>
        public async Task CheckSendRateAsync(string? tenantId, string employeeId, string? lineageId, Func<DateTime, Task<long>> count, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(count);
            DateTime since = _UtcNow().AddMinutes(-1);
            long sent = await count(since).ConfigureAwait(false);
            await EnforceAsync(new GuardCheck
            {
                Guard = GuardEnum.SendRate, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, Used = sent + 1, OncePerSinceUtc = since,
                Detail = "You sent " + sent + " messages and consults in the last minute, which is the limit."
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask whether one more post may go into a chat channel in this hour. The trips of one hour are one trip.
        /// </summary>
        /// <param name="post">The post.</param>
        /// <param name="posted">Posts the channel got since an hour ago.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip, or null when it may go out.</returns>
        /// <exception cref="ArgumentNullException">post is null.</exception>
        public Task<GuardEvent?> TestChatPostRateAsync(ChatPost post, long posted, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            return TestAsync(new GuardCheck
            {
                Guard = GuardEnum.ChatPostRate, TenantId = post.TenantId, EmployeeId = post.EmployeeId, LineageId = post.LineageId, Used = posted + 1, OncePerSinceUtc = _UtcNow().AddHours(-1), Subject = post.ConnectionId + "/" + post.ChannelId,
                Detail = "The chat channel got " + posted + " posts in the last hour, which is its limit."
            }, token);
        }

        /// <summary>
        /// Ask whether an employee may post in a chat thread once more before a person writes there. The trips of one hour are one
        /// trip.
        /// </summary>
        /// <param name="post">The post.</param>
        /// <param name="posted">Posts of employees in the thread since a person wrote there.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip, or null when it may go out.</returns>
        /// <exception cref="ArgumentNullException">post is null.</exception>
        public Task<GuardEvent?> TestChatRepliesAsync(ChatPost post, long posted, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            return TestAsync(new GuardCheck
            {
                Guard = GuardEnum.ChatReplies, TenantId = post.TenantId, EmployeeId = post.EmployeeId, LineageId = post.LineageId, Used = posted + 1, OncePerSinceUtc = _UtcNow().AddHours(-1), Subject = post.ConnectionId + "/" + post.ChannelId + "/" + post.ThreadId,
                Detail = "Employees wrote " + posted + " posts in one chat thread since a person wrote there, which is its limit."
            }, token);
        }

        /// <summary>
        /// Minutes a consult of an employee may take, or null when the guard is off.
        /// </summary>
        /// <param name="consult">The consult.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit.</returns>
        /// <exception cref="ArgumentNullException">consult is null.</exception>
        public async Task<int?> ConsultMinutesAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            Lineage? lineage = String.IsNullOrEmpty(consult.LineageId) ? null : await _Database.Lineages.ReadAsync(consult.LineageId, token).ConfigureAwait(false);
            GuardLimitSettings limit = (await Policy.EffectiveAsync(consult.TenantId, consult.AskerEmployeeId, lineage?.RootLineageId, token).ConfigureAwait(false)).ConsultTime;
            return limit.Enabled ? limit.Limit : null;
        }

        /// <summary>
        /// Record that a consult ran out of time. It is closed as unanswered, and nothing is thrown: its asker reads the state.
        /// </summary>
        /// <param name="consult">The consult.</param>
        /// <param name="minutes">The limit it was given.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip, or null when the guard was switched off meanwhile.</returns>
        /// <exception cref="ArgumentNullException">consult is null.</exception>
        public Task<GuardEvent?> RecordConsultTimeAsync(Consult consult, int minutes, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            return TestAsync(new GuardCheck
            {
                Guard = GuardEnum.ConsultTime, TenantId = consult.TenantId, EmployeeId = consult.AskerEmployeeId, OtherEmployeeId = consult.EmployeeId, LineageId = consult.LineageId, Subject = consult.Id, Used = minutes, Always = true,
                Detail = "No answer came within " + minutes + " minutes, so the consult is closed."
            }, token);
        }

        /// <summary>
        /// Whether a manager has held a question past its service time. The trip is recorded; the caller passes the question up.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="holderEmployeeId">The manager that holds it.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="subject">Id of the escalation or the finding.</param>
        /// <param name="minutes">Whole minutes it has been held.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip, or null while there is time or when the guard is off.</returns>
        public Task<GuardEvent?> TestServiceTimeAsync(string? tenantId, string holderEmployeeId, string? lineageId, string subject, long minutes, CancellationToken token = default)
        {
            return TestAsync(new GuardCheck { Guard = GuardEnum.EscalationServiceTime, TenantId = tenantId, EmployeeId = holderEmployeeId, LineageId = lineageId, Subject = subject, Used = minutes }, token);
        }

        /// <summary>
        /// Refuse an act that a guard does not allow, after the trip is recorded and its action taken. For a guard whose count the
        /// caller keeps: consults, messages, escalations, wakes and peers.
        /// </summary>
        /// <param name="check">The act and its count.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">check is null.</exception>
        /// <exception cref="GuardTrippedException">The guard does not allow it.</exception>
        public async Task EnforceAsync(GuardCheck check, CancellationToken token = default)
        {
            GuardEvent? trip = await TestAsync(check, token).ConfigureAwait(false);
            if (trip != null) throw new GuardTrippedException(trip);
        }

        /// <summary>
        /// Ask a guard about an act. A trip is recorded, escalated and its thread stopped, as the guard's row says; the caller does
        /// what the row's action names.
        /// </summary>
        /// <param name="check">The act and its count.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip, or null when the guard allows it or is off.</returns>
        /// <exception cref="ArgumentNullException">check is null.</exception>
        /// <exception cref="ArgumentException">The setting is not one of the guard's.</exception>
        public async Task<GuardEvent?> TestAsync(GuardCheck check, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(check);
            GuardRule rule = GuardDecisionTable.For(check.Guard);
            if (rule.Settings.Count == 0) throw new ArgumentException("The guard " + check.Guard + " has no limit of its own to test.", nameof(check));
            string setting = check.Setting ?? rule.Settings[0];
            if (!rule.Settings.Contains(setting)) throw new ArgumentException(setting + " is not a limit of the guard " + check.Guard + ".", nameof(check));
            Lineage? lineage = String.IsNullOrEmpty(check.LineageId) ? null : await _Database.Lineages.ReadAsync(check.LineageId, token).ConfigureAwait(false);
            GuardSettings limits = await Policy.EffectiveAsync(check.TenantId, check.EmployeeId, lineage?.RootLineageId, token).ConfigureAwait(false);
            GuardLimitSettings limit = GuardSettingCatalog.Read(limits, setting);
            long bound = check.OwnLimit < limit.Limit ? check.OwnLimit.Value : limit.Limit;
            if (!limit.Enabled || !(check.Always || rule.Trips(bound, check.Used))) return null;
            GuardEvent trip = Trip(check, rule, bound, lineage?.RootLineageId, GuardSettingCatalog.Find(setting)!.Unit);
            bool repeated = check.OncePerSinceUtc.HasValue && await _Database.GuardEvents.ExistsSinceAsync(check.Guard, check.EmployeeId, check.OncePerSinceUtc.Value, check.Subject, token).ConfigureAwait(false);
            if (repeated)
            {
                LineageTelemetry.Tripped(trip);
                return trip;
            }

            await ActAsync(trip, rule, check.ThreadId, token).ConfigureAwait(false);
            return trip;
        }

        /// <summary>
        /// Count one exchange between two employees about a subject. The exchange that reaches the limit still goes through, and
        /// holds their thread. Every later one is refused until the subject reaches a state it has not held before
        /// (<see cref="RecordStateAsync"/>).
        /// </summary>
        /// <param name="exchange">The exchange.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip of the exchange that reached the limit, or null.</returns>
        /// <exception cref="ArgumentNullException">exchange is null.</exception>
        /// <exception cref="ArgumentException">The pair or the subject is missing.</exception>
        /// <exception cref="GuardTrippedException">The pair went past the limit.</exception>
        public async Task<GuardEvent?> CountExchangeAsync(GuardExchange exchange, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(exchange);
            if (String.IsNullOrEmpty(exchange.FromEmployeeId) || String.IsNullOrEmpty(exchange.ToEmployeeId) || String.IsNullOrEmpty(exchange.Subject))
                throw new ArgumentException("An exchange names both employees and its subject.", nameof(exchange));
            Lineage? lineage = String.IsNullOrEmpty(exchange.LineageId) ? null : await _Database.Lineages.ReadAsync(exchange.LineageId, token).ConfigureAwait(false);
            GuardLimitSettings limit = (await Policy.EffectiveAsync(exchange.TenantId, exchange.FromEmployeeId, lineage?.RootLineageId, token).ConfigureAwait(false)).PingPong;
            if (!limit.Enabled) return null;
            string[] pair = { exchange.FromEmployeeId, exchange.ToEmployeeId };
            Array.Sort(pair, StringComparer.Ordinal);
            long count = await _Database.GuardLimits.CountExchangeAsync(exchange.TenantId, GuardEnum.PingPong, exchange.Subject, pair[0] + "|" + pair[1], lineage?.Id, _UtcNow(), token).ConfigureAwait(false);
            if (count < limit.Limit) return null;
            GuardRule rule = GuardDecisionTable.For(GuardEnum.PingPong);
            GuardCheck check = new GuardCheck
            {
                Guard = GuardEnum.PingPong, TenantId = exchange.TenantId, EmployeeId = exchange.FromEmployeeId, OtherEmployeeId = exchange.ToEmployeeId, LineageId = exchange.LineageId, Subject = exchange.Subject,
                ThreadId = exchange.ThreadId, Used = count
            };
            GuardEvent trip = Trip(check, rule, limit.Limit, lineage?.RootLineageId, "exchanges");
            if (count > limit.Limit)
            {
                LineageTelemetry.Tripped(trip);
                throw new GuardTrippedException(trip);
            }

            await ActAsync(trip, rule, exchange.ThreadId, token).ConfigureAwait(false);
            return trip;
        }

        /// <summary>
        /// Record that a subject reached a state: a finding changed state, work on it was committed, an answer was accepted. Only a
        /// state the subject has not held before starts its exchanges over, so going back and forth between two states does not.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="subject">The subject, as its exchanges name it.</param>
        /// <param name="state">The state: a finding's state, or the tree of a commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the subject held the state before.</returns>
        public Task<bool> RecordStateAsync(string? tenantId, string subject, string state, CancellationToken token = default)
        {
            return _Database.GuardLimits.RecordStateAsync(tenantId, subject, state, _UtcNow(), token);
        }

        /// <summary>
        /// Record work committed in a lineage. A change the lineage has not held before starts the exchanges in it over; committing
        /// the same change again does not.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">The lineage.</param>
        /// <param name="change">The diff, or the tree of the commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the lineage held the change before.</returns>
        public Task<bool> RecordCommitAsync(string? tenantId, string lineageId, string change, CancellationToken token = default)
        {
            return _Database.GuardLimits.RecordLineageStateAsync(tenantId, lineageId, "commit:" + ReviewRoundFingerprint.OfChange(change), _UtcNow(), token);
        }

        /// <summary>
        /// Record that a question of a lineage was answered, which is a new state for everyone who works in it. The same question
        /// answered again is not.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">The lineage.</param>
        /// <param name="question">What makes it the same question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was answered before.</returns>
        public Task<bool> RecordAnswerAsync(string? tenantId, string lineageId, string question, CancellationToken token = default)
        {
            return _Database.GuardLimits.RecordLineageStateAsync(tenantId, lineageId, "answer:" + question, _UtcNow(), token);
        }

        /// <summary>
        /// Give one lineage a limit of its own, when a person releases its freeze with one.
        /// </summary>
        /// <param name="freeze">The freeze of the guard, on a lineage.</param>
        /// <param name="limit">The limit.</param>
        /// <param name="userId">The person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        internal async Task ExtendAsync(Freeze freeze, long limit, string? userId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            Lineage? root = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
            await _Database.GuardLimits.SetAsync(new GuardLimit
            {
                TenantId = freeze.TenantId ?? "", Scope = GuardLimitScopeEnum.Lineage, ScopeId = root?.RootLineageId ?? freeze.ScopeId!, Setting = SettingFor(freeze.Guard!.Value, root), Enabled = true, Limit = limit, SetByUserId = userId, SetUtc = _UtcNow()
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// After a person let a frozen lineage go on as it is: when it had used more than one more allowance covers, because a lot
        /// of work was added at once or the limit was lowered, give it a limit of what it used and as much again. It would
        /// freeze again at its next step otherwise.
        /// </summary>
        /// <param name="freeze">The freeze that was released.</param>
        /// <param name="userId">The person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        internal async Task AllowAsMuchAgainAsync(Freeze freeze, string? userId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            if (freeze.PlacedBy != FreezePlacerEnum.Guard || freeze.Scope != FreezeScopeEnum.Lineage || (freeze.Guard != GuardEnum.LineageWork && freeze.Guard != GuardEnum.LineageAge)) return;
            Lineage? root = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
            if (root == null) return;
            string setting = SettingFor(freeze.Guard.Value, root);
            GuardLimitInForce limit = (await Policy.ReadAsync(root.TenantId, root.RootEmployeeId, root.RootLineageId, token).ConfigureAwait(false)).Single(l => l.Setting == setting);
            if (!limit.Enabled) return;
            long needed = await SmallestExtensionAsync(freeze, token).ConfigureAwait(false);
            if (await AllowanceAsync(freeze.Guard.Value, root.RootLineageId, limit, DateTime.MinValue, token).ConfigureAwait(false) >= needed) return;
            await ExtendAsync(freeze, Math.Min(needed - 1 + limit.Limit, Int32.MaxValue), userId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// What a guard that froze a lineage counts in it now, and the limit it stopped at.
        /// </summary>
        /// <param name="freeze">The freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The smallest limit that would let the lineage go on.</returns>
        internal async Task<long> SmallestExtensionAsync(Freeze freeze, CancellationToken token)
        {
            Lineage? root = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
            if (root == null) return 1;
            if (freeze.Guard == GuardEnum.LineageAge) return (long)(_UtcNow() - root.CreatedUtc).TotalDays + 1;
            return (await _Database.Lineages.ReadTotalsAsync(root.RootLineageId, token).ConfigureAwait(false)).Work + 1;
        }

        /// <summary>
        /// The limit in force for a root or an organization, with the allowances that earlier releases added.
        /// </summary>
        internal Task<long> AllowedAsync(GuardEnum guard, string scopeId, GuardLimitInForce limit, DateTime sinceUtc, CancellationToken token)
        {
            return AllowanceAsync(guard, scopeId, limit, sinceUtc, token);
        }

        /// <summary>
        /// The limit of a guard that applies to a lineage: an objective may stay open longer.
        /// </summary>
        internal static string SettingFor(GuardEnum guard, Lineage? lineage)
        {
            return guard == GuardEnum.LineageAge && lineage?.RootKind == LineageRootKindEnum.Objective ? "objectiveAge" : GuardDecisionTable.For(guard).Settings[0];
        }

        /// <summary>
        /// Refuse an act of assign_work that names more direct reports than the fan-out width allows. Every refusal is a trip.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that assigns.</param>
        /// <param name="lineageId">The lineage of the run that assigns, or null.</param>
        /// <param name="width">Assignments the act names.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The width is over the limit.</exception>
        public Task CheckFanOutWidthAsync(string? tenantId, string employeeId, string? lineageId, int width, CancellationToken token = default)
        {
            return EnforceAsync(new GuardCheck
            {
                Guard = GuardEnum.FanOutWidth, TenantId = tenantId, EmployeeId = employeeId, LineageId = lineageId, Used = width,
                Detail = "This act assigns work to " + width + " employees at once, which is more than the limit. Nothing was assigned: name fewer, and the rest in a later act."
            }, token);
        }

        /// <summary>
        /// Check the guards that count work, after work was added to a lineage.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public async Task AfterWorkAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            List<GuardLimitInForce> limits = await Policy.ReadAsync(lineage.TenantId, lineage.RootEmployeeId, lineage.RootLineageId, token).ConfigureAwait(false);
            GuardLimitInForce work = limits.Single(l => l.Setting == "lineageWork");
            if (work.Enabled)
            {
                LineageTotals totals = await _Database.Lineages.ReadTotalsAsync(lineage.RootLineageId, token).ConfigureAwait(false);
                if (totals.Work > work.Limit && (lineage.RootEmployeeId != null || totals.HighestHop > 0 || totals.Lineages > 1))
                {
                    long limit = await AllowanceAsync(GuardEnum.LineageWork, lineage.RootLineageId, work, DateTime.MinValue, token).ConfigureAwait(false);
                    if (totals.Work > limit)
                        await FreezeAsync(GuardEnum.LineageWork, lineage, limit, totals.Work, "This work caused " + totals.Work + " missions and answers, and its limit is " + limit + ". A person decides whether it goes on or ends.", token).ConfigureAwait(false);
                }
            }

            GuardLimitInForce runs = limits.Single(l => l.Setting == "runsPerDay");
            if (runs.Enabled && lineage.RootEmployeeId != null)
            {
                DateTime today = _UtcNow().Date;
                long used = await _Database.Lineages.CountMissionsAsync(lineage.TenantId, lineage.RootEmployeeId, today, token).ConfigureAwait(false)
                    + await Turns.CountAsync(lineage.TenantId, lineage.RootEmployeeId, today, token).ConfigureAwait(false);
                if (used <= runs.Limit) return;
                long limit = await AllowanceAsync(GuardEnum.RunsPerDay, lineage.RootEmployeeId, runs, today, token).ConfigureAwait(false);
                if (used > limit)
                    await FreezeAsync(GuardEnum.RunsPerDay, lineage, limit, used, "The organization ran " + used + " turns and missions today and its limit is " + limit + ". Release it to allow as many again.", token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Freeze the roots that have been open longer than their limit. The health check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were frozen.</returns>
        public async Task<int> CheckAgesAsync(CancellationToken token = default)
        {
            DateTime now = _UtcNow();
            await _Database.GuardLimits.DeleteStaleAsync(now - _CounterAge, token).ConfigureAwait(false);
            long lowest = Int64.MaxValue;
            foreach (GuardLimitInForce limit in Policy.Server().Where(l => l.Enabled && _AgeSettings.Contains(l.Setting))) lowest = Math.Min(lowest, limit.Limit);
            lowest = Math.Min(lowest, await _Database.GuardLimits.LowestAsync(_AgeSettings, token).ConfigureAwait(false) ?? Int64.MaxValue);
            if (lowest > 36500) return 0;
            int frozen = 0;
            foreach (Lineage root in await _Database.Lineages.EnumerateRootsAsync(now.AddDays(-lowest), _MaxRootsPerSweep, token).ConfigureAwait(false))
            {
                string setting = SettingFor(GuardEnum.LineageAge, root);
                GuardLimitInForce days = (await Policy.ReadAsync(root.TenantId, root.RootEmployeeId, root.Id, token).ConfigureAwait(false)).Single(l => l.Setting == setting);
                long age = (long)(now - root.CreatedUtc).TotalDays;
                if (!days.Enabled || age < days.Limit) continue;
                long limit = await AllowanceAsync(GuardEnum.LineageAge, root.Id, days, DateTime.MinValue, token).ConfigureAwait(false);
                if (age < limit) continue;
                if (await FreezeAsync(GuardEnum.LineageAge, root, limit, age, "This work has been open for " + age + " days, and its limit is " + limit + ". A person decides whether it goes on or ends.", token).ConfigureAwait(false)) frozen++;
            }
            return frozen;
        }

        /// <summary>
        /// Check the budgets, at most once a minute. The health check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many tripped.</returns>
        public async Task<int> SweepBudgetsAsync(CancellationToken token = default)
        {
            DateTime now = _UtcNow();
            if (now < _NextBudgetSweepUtc) return 0;
            _NextBudgetSweepUtc = now + _BetweenBudgetSweeps;
            return await CheckBudgetsAsync(token).ConfigureAwait(false);
        }

        /// <summary>
        /// Check every budget that a person set: one that is used up warns once in its period, or freezes its scope until a
        /// person releases it. With no budget it does nothing.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many tripped.</returns>
        public async Task<int> CheckBudgetsAsync(CancellationToken token = default)
        {
            int tripped = 0;
            foreach (Budget budget in await _Database.Budgets.EnumerateAsync(null, token).ConfigureAwait(false))
            {
                try
                {
                    if (await CheckBudgetAsync(budget, token).ConfigureAwait(false)) tripped++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "budget " + budget.Id + " was not checked: " + ex.Message);
                }
            }

            return tripped;
        }

        /// <summary>
        /// The four guards on a hire by an employee (tree depth, span, headcount and hire rate), each with its limit and what it
        /// would count with the hire. Writes nothing.
        /// </summary>
        /// <param name="facts">What the guards count.</param>
        /// <param name="guards">The limits in force for the employee that hires.</param>
        /// <returns>One line for each guard, in the order they are checked.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static List<HireGuardLine> DescribeHire(HireGuardFacts facts, GuardSettings guards)
        {
            ArgumentNullException.ThrowIfNull(facts);
            ArgumentNullException.ThrowIfNull(guards);
            return new List<HireGuardLine>
            {
                Line(GuardEnum.TreeDepth, guards.TreeDepth, facts.Depth),
                Line(GuardEnum.Span, guards.Span, facts.Reports + 1),
                Line(GuardEnum.Headcount, guards.Headcount, facts.Headcount + 1),
                Line(GuardEnum.HireRate, guards.HireRate, facts.HiresToday + 1)
            };
        }

        /// <summary>
        /// The first guard a hire by an employee would trip, as the event to record, or null when it passes them all. Tree depth
        /// and span refuse the hire; headcount and hire rate turn it into a hire request. Writes nothing.
        /// </summary>
        /// <param name="facts">What the guards count.</param>
        /// <param name="guards">The limits in force for the employee that hires.</param>
        /// <returns>The trip, or null.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public GuardEvent? EvaluateHire(HireGuardFacts facts, GuardSettings guards)
        {
            ArgumentNullException.ThrowIfNull(facts);
            HireGuardLine? tripped = DescribeHire(facts, guards).FirstOrDefault(l => !l.Passes);
            if (tripped == null) return null;
            string detail;
            switch (tripped.Guard)
            {
                case GuardEnum.TreeDepth: detail = "The new employee would stand " + tripped.Used + " levels below the root executive and the limit is " + tripped.Limit + ". Hire under a manager higher up."; break;
                case GuardEnum.Span: detail = "The manager would have " + tripped.Used + " direct reports and the limit is " + tripped.Limit + ". Hire under another manager."; break;
                case GuardEnum.Headcount: detail = "The organization would have " + tripped.Used + " employees and the limit is " + tripped.Limit + ". A person decides on the hire."; break;
                default: detail = "This would be hire " + tripped.Used + " today and the limit is " + tripped.Limit + ". A person decides on the hire."; break;
            }

            return new GuardEvent
            {
                TenantId = facts.TenantId, Guard = tripped.Guard, Action = tripped.Action, LineageId = facts.LineageId, EmployeeId = facts.HirerEmployeeId,
                Limit = tripped.Limit, Used = tripped.Used, Detail = detail, CreatedUtc = _UtcNow()
            };
        }

        /// <summary>
        /// Record a trip that a caller found with an Evaluate method: the guard event, the log line and the counter.
        /// </summary>
        /// <param name="trip">The trip.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">trip is null.</exception>
        public Task RecordAsync(GuardEvent trip, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trip);
            return WriteAsync(trip, token);
        }

        private async Task<bool> CheckBudgetAsync(Budget budget, CancellationToken token)
        {
            Lineage? root = budget.Scope == BudgetScopeEnum.Lineage ? await _Database.Lineages.ReadAsync(budget.ScopeId!, token).ConfigureAwait(false) : null;
            if (budget.Scope == BudgetScopeEnum.Lineage && (root == null || root.State == LineageStateEnum.Closed)) return false;
            BudgetStatus status = await Meter.MeasureAsync(budget, token).ConfigureAwait(false);
            if (!status.Reached || status.FreezeId != null) return false;

            DateTime now = _UtcNow();
            bool freezes = budget.Action == BudgetActionEnum.Freeze;
            GuardEvent trip = new GuardEvent
            {
                TenantId = budget.TenantId, Guard = GuardEnum.Budget, Action = freezes ? GuardDecisionTable.For(GuardEnum.Budget).Action : GuardActionEnum.Warn, BudgetId = budget.Id,
                EmployeeId = budget.Scope == BudgetScopeEnum.Employee || budget.Scope == BudgetScopeEnum.Subtree ? budget.ScopeId : root?.RootEmployeeId,
                LineageId = root?.Id, RootLineageId = root?.Id, Limit = BudgetText.ToGuardUnits(budget.Measure, status.Limit), Used = BudgetText.ToGuardUnits(budget.Measure, status.Used!.Value),
                Detail = BudgetText.Describe(budget, status) + (freezes ? " Release it to allow as much again, or raise the budget." : " Work goes on."), CreatedUtc = now
            };
            if (!freezes)
            {
                if (!await _Database.Budgets.TryMarkWarnedAsync(budget.Id, status.PeriodStartUtc ?? DateTime.MinValue, now, token).ConfigureAwait(false)) return false;
                await WriteAsync(trip, token).ConfigureAwait(false);
                return true;
            }

            Freeze freeze = await _Freezes.PlaceAsync(new Freeze
            {
                TenantId = budget.TenantId, Scope = BudgetText.FreezeScopeOf(budget.Scope), ScopeId = budget.ScopeId, Reason = trip.Detail, PlacedBy = FreezePlacerEnum.Guard, Guard = GuardEnum.Budget, BudgetId = budget.Id, CreatedUtc = now
            }, token).ConfigureAwait(false);
            trip.FreezeId = freeze.Id;
            await WriteAsync(trip, token).ConfigureAwait(false);
            return true;
        }

        private static HireGuardLine Line(GuardEnum guard, GuardLimitSettings settings, long used)
        {
            return new HireGuardLine
            {
                Guard = guard, Enabled = settings.Enabled, Limit = settings.Limit, Used = used, Passes = !settings.Enabled || used <= settings.Limit, Action = GuardDecisionTable.For(guard).Action
            };
        }

        private GuardEvent Trip(GuardCheck check, GuardRule rule, long limit, string? rootLineageId, string unit)
        {
            return new GuardEvent
            {
                TenantId = check.TenantId, Guard = check.Guard, Action = rule.Action, LineageId = check.LineageId, RootLineageId = rootLineageId, EmployeeId = check.EmployeeId, Subject = check.Subject,
                OtherEmployeeId = check.OtherEmployeeId, Limit = limit, Used = check.Used, CreatedUtc = _UtcNow(),
                Detail = (check.Detail ?? "The guard " + check.Guard + " counts " + rule.Counts + ". This makes " + check.Used + " and the limit is " + limit + " (" + unit + ").") + " " + rule.Advice
            };
        }

        // Escalate and stop the thread first, so the stored event says what was done. Neither may hide the trip.
        private async Task ActAsync(GuardEvent trip, GuardRule rule, string? threadId, CancellationToken token)
        {
            if (rule.Escalates && Escalations != null)
            {
                try
                {
                    trip.EscalationId = await Escalations.RaiseAsync(trip, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "could not escalate a trip of " + trip.Guard + ": " + ex.Message);
                }
            }

            if (!String.IsNullOrEmpty(threadId) && Threads != null && (rule.Action == GuardActionEnum.FreezeThread || rule.Action == GuardActionEnum.CloseThread))
            {
                try
                {
                    await Threads.StopAsync(threadId, trip, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "could not stop thread " + threadId + " after a trip of " + trip.Guard + ": " + ex.Message);
                }
            }

            await WriteAsync(trip, token).ConfigureAwait(false);
        }

        // A limit that a person gave the lineage counts from when it was given; the releases before it added to the old one.
        private async Task<long> AllowanceAsync(GuardEnum guard, string scopeId, GuardLimitInForce limit, DateTime sinceUtc, CancellationToken token)
        {
            if (limit.Source == GuardLimitScopeEnum.Lineage)
            {
                GuardLimit? given = (await _Database.GuardLimits.EnumerateForLineageAsync(scopeId, token).ConfigureAwait(false)).FirstOrDefault(l => l.Setting == limit.Setting);
                if (given != null && given.SetUtc > sinceUtc) sinceUtc = given.SetUtc;
            }

            return limit.Limit * (1 + await _Database.Freezes.CountGuardReleasesAsync(guard, scopeId, sinceUtc, token).ConfigureAwait(false));
        }

        private async Task<bool> FreezeAsync(GuardEnum guard, Lineage lineage, long limit, long used, string detail, CancellationToken token)
        {
            GuardActionEnum action = GuardDecisionTable.For(guard).Action;
            bool organization = action == GuardActionEnum.FreezeOrganization;
            string scopeId = organization ? lineage.RootEmployeeId! : lineage.RootLineageId;
            if ((await _Database.Freezes.EnumerateActiveAsync(lineage.TenantId, token).ConfigureAwait(false)).Any(f => f.Guard == guard && f.ScopeId == scopeId)) return false;
            Freeze freeze = await _Freezes.PlaceAsync(new Freeze
            {
                TenantId = lineage.TenantId, Scope = organization ? FreezeScopeEnum.Subtree : FreezeScopeEnum.Lineage, ScopeId = scopeId, Reason = detail, PlacedBy = FreezePlacerEnum.Guard, Guard = guard, CreatedUtc = _UtcNow()
            }, token).ConfigureAwait(false);
            await WriteAsync(new GuardEvent
            {
                TenantId = lineage.TenantId, Guard = guard, Action = action, LineageId = lineage.Id, RootLineageId = lineage.RootLineageId, EmployeeId = lineage.RootEmployeeId, FreezeId = freeze.Id,
                Limit = limit, Used = used, Detail = detail, CreatedUtc = _UtcNow()
            }, token).ConfigureAwait(false);
            return true;
        }

        private async Task WriteAsync(GuardEvent trip, CancellationToken token)
        {
            _Logging.Warn(_Header + trip.Guard + " tripped: " + trip.Detail);
            Lineage? lineage = String.IsNullOrEmpty(trip.LineageId) ? null : await _Database.Lineages.ReadAsync(trip.LineageId, token).ConfigureAwait(false);
            if (lineage != null)
            {
                trip.RootLineageId ??= lineage.RootLineageId;
                trip.Chain = await GuardChain.ReadAsync(_Database, lineage, token).ConfigureAwait(false);
            }
            await _Database.GuardEvents.CreateAsync(trip, token).ConfigureAwait(false);
            LineageTelemetry.Tripped(trip);
            _Freezes.Events?.GuardTripped(new GuardTripped(trip));
        }
    }
}
