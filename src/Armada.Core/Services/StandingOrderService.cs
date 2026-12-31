namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Standing orders and their revisions (AG-5.5), and the wakes a person reads. A person sets orders on the employees they
    /// may see, and changes those they requested or whose employee they may edit. An employee sets its own (SetStandingOrders)
    /// and its team's (a retune of the one below); the tool layer checks the authority, and this service the place in the tree.
    /// Every order records the person on whose request it was made: what its wakes do is checked against that person (AG-2.14).
    /// An order an employee made for itself acts for the owner of its root executive.
    /// </summary>
    public sealed class StandingOrderService
    {
        #region Public-Members

        /// <summary>
        /// The longest text of one field of an order.
        /// </summary>
        public const int MaxFieldLength = 8000;

        /// <summary>
        /// The longest title.
        /// </summary>
        public const int MaxTitleLength = 200;

        /// <summary>
        /// Called when an order changed, for the wake.changed event.
        /// </summary>
        public Action<StandingOrder>? OnChanged { get; set; } = null;

        /// <summary>
        /// Withdraws the Needs You item of an order a person answers, or null for none.
        /// </summary>
        public IWakeDesk? Desk { get; set; } = null;

        /// <summary>
        /// The retune rules an order set on a report answers to (locks, limits and the retune event), or null for none.
        /// </summary>
        public RetuneService? Retunes { get; set; } = null;

        /// <summary>
        /// The one-time wakes, which belong to no order.
        /// </summary>
        public OneTimeWakeService Once { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[StandingOrderService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly IWakeScheduler _Scheduler;
        private readonly OrganizationTreeService _Tree;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="scheduler">The wake scheduler, for a wake now.</param>
        /// <param name="time">Clock; the system clock when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public StandingOrderService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, IWakeScheduler scheduler, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _Tree = new OrganizationTreeService(database);
            _Time = time ?? TimeProvider.System;
            Once = new OneTimeWakeService(database, settings, this, _Time);
        }

        #endregion

        #region Internal-Members

        /// <summary>
        /// A number in [0, 1) for the jitter. Tests set it.
        /// </summary>
        internal Func<double> Sample { get; set; } = () => Random.Shared.NextDouble();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create an order. An Active order comes due after its minimum interval, or at the next occurrence of its cron
        /// expression.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">The order is incomplete, its schedule is refused, or the employee is remote.</exception>
        /// <exception cref="KeyNotFoundException">No such employee, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not set orders on the employee.</exception>
        public async Task<StandingOrder> CreateAsync(AuthContext caller, StandingOrderRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RefuseMission(caller);
            if (String.IsNullOrWhiteSpace(request.EmployeeId)) throw new ArgumentException("EmployeeId is required: the employee that follows the order, by id or name.", "EmployeeId");
            if (String.IsNullOrWhiteSpace(request.Objective)) throw new ArgumentException("Objective is required: what the employee looks after.", "Objective");
            Employee employee = await FindEmployeeAsync(caller, request.EmployeeId.Trim(), token).ConfigureAwait(false);
            if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired and follows no orders.", "EmployeeId");
            string? remote = RemoteWakeRule.Refusal(employee);
            if (remote != null) throw new StandingOrderRefusedException(RemoteWakeRule.ErrorCode, remote, "EmployeeId");
            StandingOrderOriginEnum origin = await CheckPlaceAsync(caller, employee, token).ConfigureAwait(false);
            if (request.State.HasValue && request.State.Value != StandingOrderStateEnum.Draft && request.State.Value != StandingOrderStateEnum.Active)
                throw new ArgumentException("A new order is Draft or Active.", "State");

            DateTime now = Now();
            StandingOrderDefinition definition = Apply(new StandingOrderDefinition(), request);
            if (String.IsNullOrWhiteSpace(definition.Title)) definition.Title = TitleOf(definition.Objective);
            Check(definition, now);
            string? requester = await RequesterAsync(caller, employee, token).ConfigureAwait(false);
            await SettleWorkerAsync(definition, request, employee, requester, token).ConfigureAwait(false);
            await CheckRetuneAsync(caller, employee, RetuneClassEnum.StandingOrder, token).ConfigureAwait(false);
            StandingOrder order = new StandingOrder
            {
                TenantId = employee.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = employee.Id,
                Definition = definition,
                State = request.State ?? StandingOrderStateEnum.Active,
                Revision = 1,
                Origin = origin,
                RequestedByUserId = requester,
                CreatedByEmployeeId = caller.EmployeeId,
                ConversationId = await WakeConversation.OfAsync(_Database, caller, employee, token).ConfigureAwait(false),
                CurrentIntervalMinutes = StandingOrderSchedule.MinMinutes(definition, _Settings.Wakes),
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            if (order.State == StandingOrderStateEnum.Active)
            {
                await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, order.TenantId, TenantLimitKindEnum.StandingOrders, token).ConfigureAwait(false);
                order.NextDueUtc = FirstDue(order, now);
            }

            StandingOrderRevision revision = RevisionOf(order, caller, "Created", request.Reason, now);
            order = await _Database.StandingOrders.CreateAsync(order, revision, token).ConfigureAwait(false);
            _Logging.Info(_Header + "order " + order.Id + " set on " + employee.Id + " by " + (caller.EmployeeId ?? caller.UserId ?? "?"));
            Changed(order);
            await RetunedAsync(caller, employee, RetuneClassEnum.StandingOrder, order, token).ConfigureAwait(false);
            return order;
        }

        /// <summary>
        /// Change an order. A field left out stays as it is. A change of schedule starts the interval again at its minimum.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="request">The change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">The change is refused.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not change it.</exception>
        /// <exception cref="InvalidOperationException">The order changed meanwhile.</exception>
        public async Task<StandingOrder> UpdateAsync(AuthContext caller, string? id, StandingOrderRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            StandingOrder order = await EditableAsync(caller, id, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(request.EmployeeId) && !String.Equals(request.EmployeeId.Trim(), order.EmployeeId, StringComparison.Ordinal))
            {
                Employee? named = await _Database.Employees.ReadAsync(order.TenantId, request.EmployeeId.Trim(), token).ConfigureAwait(false)
                    ?? await EmployeeNameLookup.ReadAsync(_Database, order.TenantId, request.EmployeeId.Trim(), token).ConfigureAwait(false);
                if (named == null || named.Id != order.EmployeeId) throw new ArgumentException("An order's employee cannot change. Create an order on the other employee and pause this one.", "EmployeeId");
            }

            if (request.State.HasValue) throw new ArgumentException("Change the state with pause and resume.", "State");
            StandingOrderDefinition definition = Apply(order.Definition.Clone(), request);
            await SettleWorkerAsync(definition, request, await EmployeeOfAsync(order, token).ConfigureAwait(false), order.RequestedByUserId, token).ConfigureAwait(false);
            return await ChangeAsync(caller, order, definition, request.Reason, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Pause an order: it stops coming due, and a wake that runs finishes.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not change it.</exception>
        /// <exception cref="InvalidOperationException">The order is a Draft, or changed meanwhile.</exception>
        public async Task<StandingOrder> PauseAsync(AuthContext caller, string? id, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            StandingOrder order = await EditableAsync(caller, id, token).ConfigureAwait(false);
            if (order.State == StandingOrderStateEnum.Paused && !order.IsHeld) return order;
            Employee employee = await EmployeeOfAsync(order, token).ConfigureAwait(false);
            RefuseOwnHold(caller, order);
            await CheckRetuneAsync(caller, employee, RetuneClassEnum.WakeTuning, token).ConfigureAwait(false);
            DateTime now = Now();
            int expected = order.Revision;
            string? answered = order.HeldItemId;
            WakeOutcomeService.ClearHold(order);
            order.State = StandingOrderStateEnum.Paused;
            order.NextDueUtc = null;
            order.PausedReason = String.IsNullOrWhiteSpace(reason) ? "Paused by " + (caller.PrincipalDisplay ?? caller.EmployeeId ?? caller.UserId ?? "a person") + "." : reason.Trim();
            order.Revision++;
            order.LastUpdateUtc = now;
            await StoreAsync(order, expected, RevisionOf(order, caller, "Paused", reason, now), token).ConfigureAwait(false);
            await AnsweredAsync(answered, order, token).ConfigureAwait(false);
            await RetunedAsync(caller, employee, RetuneClassEnum.WakeTuning, order, token).ConfigureAwait(false);
            return order;
        }

        /// <summary>
        /// Resume an order, or activate a Draft. Resuming answers a hold the order was under, clears its failure count and
        /// starts its interval again at the minimum.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not change it.</exception>
        /// <exception cref="InvalidOperationException">The order changed meanwhile.</exception>
        public async Task<StandingOrder> ResumeAsync(AuthContext caller, string? id, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            StandingOrder order = await EditableAsync(caller, id, token).ConfigureAwait(false);
            if (order.State == StandingOrderStateEnum.Active && !order.IsHeld) return order;
            Employee employee = await EmployeeOfAsync(order, token).ConfigureAwait(false);
            RefuseOwnHold(caller, order);
            await CheckRetuneAsync(caller, employee, RetuneClassEnum.WakeTuning, token).ConfigureAwait(false);
            DateTime now = Now();
            int expected = order.Revision;
            string? answered = order.HeldItemId;
            Check(order.Definition, now);
            // A draft is not counted; a paused order is.
            if (order.State == StandingOrderStateEnum.Draft)
                await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, order.TenantId, TenantLimitKindEnum.StandingOrders, token).ConfigureAwait(false);
            string change = order.State == StandingOrderStateEnum.Draft ? "Activated" : "Resumed";
            order.State = StandingOrderStateEnum.Active;
            order.PausedReason = null;
            order.ConsecutiveFailures = 0;
            WakeOutcomeService.ClearHold(order);
            order.CurrentIntervalMinutes = StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes);
            order.NextDueUtc = FirstDue(order, now);
            order.Revision++;
            order.LastUpdateUtc = now;
            await StoreAsync(order, expected, RevisionOf(order, caller, change, reason, now), token).ConfigureAwait(false);
            await AnsweredAsync(answered, order, token).ConfigureAwait(false);
            await RetunedAsync(caller, employee, RetuneClassEnum.WakeTuning, order, token).ConfigureAwait(false);
            return order;
        }

        /// <summary>
        /// Wake an order now. The wake is recorded as manual and does not move the schedule.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="note">What to tell the turn, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not wake it.</exception>
        /// <exception cref="InvalidOperationException">The order is a Draft or Paused, or a wake of it runs.</exception>
        public async Task<Wake> WakeAsync(AuthContext caller, string? id, string? note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            StandingOrder order = await EditableAsync(caller, id, token).ConfigureAwait(false);
            if (order.State == StandingOrderStateEnum.Paused) throw new InvalidOperationException("Standing order " + order.Id + " is paused. Resume it before you wake it.");
            return await _Scheduler.WakeNowAsync(new WakeRequest
            {
                StandingOrderId = order.Id,
                Source = WakeSourceEnum.Manual,
                SourceReference = caller.EmployeeId ?? caller.UserId,
                Note = note
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// An order with its bounds, the wake that runs, and the latest outcomes.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        public async Task<StandingOrderDetail> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            StandingOrder order = await VisibleAsync(caller, id, token).ConfigureAwait(false);
            Employee? employee = await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
            StandingOrderDetail detail = new StandingOrderDetail
            {
                Order = order,
                EmployeeName = employee?.Name,
                MinIntervalMinutes = StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes),
                MaxIntervalMinutes = StandingOrderSchedule.MaxMinutes(order.Definition, _Settings.Wakes),
                OpenWake = await _Database.Wakes.ReadOpenAsync(order.Id, token).ConfigureAwait(false),
                RecentWakes = await _Database.Wakes.EnumerateRecentAsync(order.Id, 10, token).ConfigureAwait(false)
            };
            await SayWaitingAsync(detail.OpenWake == null ? detail.RecentWakes : detail.RecentWakes.Append(detail.OpenWake), token).ConfigureAwait(false);
            return detail;
        }

        /// <summary>
        /// One page of the orders the caller may see: those of the employees it can see, or for an employee those of itself and
        /// its team.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<StandingOrder>> EnumerateAsync(AuthContext caller, EnumerationQuery query, StandingOrderCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.StandingOrders.EnumeratePageAsync(query, ScopedEnumerationFilter.ForEmployees(caller), criteria, token);
        }

        /// <summary>
        /// The revisions of an order, oldest first.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Order id.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        /// <exception cref="KeyNotFoundException">No such order, or the caller may not see it.</exception>
        public async Task<EnumerationResult<StandingOrderRevision>> EnumerateRevisionsAsync(AuthContext caller, string? id, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            StandingOrder order = await VisibleAsync(caller, id, token).ConfigureAwait(false);
            return await _Database.StandingOrders.EnumerateRevisionsAsync(order.Id, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// A wake.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Wake id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such wake, or the caller may not see it.</exception>
        public async Task<Wake> ReadWakeAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Wake? wake = String.IsNullOrWhiteSpace(id) ? null : await _Database.Wakes.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            Employee? employee = wake == null ? null : await _Database.Employees.ReadAsync(wake.EmployeeId, token).ConfigureAwait(false);
            if (wake == null || !CanSee(caller, wake.TenantId, employee)) throw new KeyNotFoundException("Wake not found: " + id + ". List the wakes to see their ids.");
            await SayWaitingAsync(new[] { wake }, token).ConfigureAwait(false);
            return OneTimeWakePrivacy.For(caller, wake, employee);
        }

        /// <summary>
        /// One page of the wakes the caller may see, newest last.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<Wake>> EnumerateWakesAsync(AuthContext caller, EnumerationQuery query, WakeCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            EnumerationResult<Wake> page = await _Database.Wakes.EnumeratePageAsync(query, ScopedEnumerationFilter.ForEmployees(caller), criteria, token).ConfigureAwait(false);
            await SayWaitingAsync(page.Objects, token).ConfigureAwait(false);
            Dictionary<string, Employee?> asked = new Dictionary<string, Employee?>(StringComparer.Ordinal);
            foreach (Wake wake in page.Objects.Where(w => !String.IsNullOrEmpty(w.ConversationId)))
            {
                if (!asked.TryGetValue(wake.EmployeeId, out Employee? employee)) asked[wake.EmployeeId] = employee = await _Database.Employees.ReadAsync(wake.EmployeeId, token).ConfigureAwait(false);
                OneTimeWakePrivacy.For(caller, wake, employee);
            }

            return page;
        }

        /// <summary>
        /// When an employee wakes by itself next and why, or that nothing wakes it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee, by id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The next wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such employee, or the caller may not see it.</exception>
        public async Task<NextWake> ReadNextWakeAsync(AuthContext caller, string? employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Employee found = await FindEmployeeAsync(caller, employee ?? "", token).ConfigureAwait(false);
            string tenant = found.TenantId ?? Constants.DefaultTenantId;
            NextWake next = (await _Database.Wakes.EnumerateNextAsync(tenant, found.Id, token).ConfigureAwait(false)).FirstOrDefault() ?? new NextWake { EmployeeId = found.Id };
            next.Frozen = found.Status == EmployeeStatusEnum.Frozen || await new FreezeGate(_Database).FindHoldAsync(tenant, found.Id, null, token).ConfigureAwait(false) != null;
            return next;
        }

        /// <summary>
        /// Whether a person may change an order and answer what its wakes raise: the person who requested it, the owner of its
        /// employee, and those who may edit the employee.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="order">The order.</param>
        /// <param name="employee">The employee that follows it, or null when it is gone.</param>
        /// <returns>True when they may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or order is null.</exception>
        public static bool MayAnswer(AuthContext caller, StandingOrder order, Employee? employee)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(order);
            if (!String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, order.RequestedByUserId, StringComparison.Ordinal)) return true;
            if (employee == null) return caller.IsAdmin || caller.IsTenantAdmin && String.Equals(caller.TenantId, order.TenantId, StringComparison.Ordinal);
            return ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId)
                || !String.IsNullOrEmpty(caller.UserId) && String.Equals(employee.OwnerUserId, caller.UserId, StringComparison.Ordinal);
        }

        // Puts back a definition as a manifest found it, unless the order changed again since.
        internal async Task<StandingOrder> RestoreAsync(AuthContext caller, string id, StandingOrderDefinition definition, int? revision, string? reason, CancellationToken token)
        {
            StandingOrder order = await EditableAsync(caller, id, token).ConfigureAwait(false);
            if (revision.HasValue && order.Revision != revision.Value) throw new InvalidOperationException("Standing order " + order.Definition.Title + " changed again after the apply, so it stays.");
            return await ChangeAsync(caller, order, definition.Clone(), reason, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<StandingOrder> ChangeAsync(AuthContext caller, StandingOrder order, StandingOrderDefinition definition, string? reason, CancellationToken token)
        {
            DateTime now = Now();
            int expected = order.Revision;
            StandingOrderDefinition before = order.Definition;
            if (String.IsNullOrWhiteSpace(definition.Title)) definition.Title = TitleOf(definition.Objective);
            if (String.IsNullOrWhiteSpace(definition.Objective)) throw new ArgumentException("Objective cannot be empty.", "Objective");
            Check(definition, now);
            order.Definition = definition;
            bool reschedule = before.Schedule != definition.Schedule || before.MinIntervalMinutes != definition.MinIntervalMinutes || before.MaxIntervalMinutes != definition.MaxIntervalMinutes
                || !String.Equals(before.CronExpression, definition.CronExpression, StringComparison.Ordinal) || !String.Equals(before.TimeZone, definition.TimeZone, StringComparison.Ordinal);
            if (reschedule)
            {
                order.CurrentIntervalMinutes = StandingOrderSchedule.MinMinutes(definition, _Settings.Wakes);
                if (order.State == StandingOrderStateEnum.Active && !order.IsHeld) order.NextDueUtc = FirstDue(order, now);
            }

            order.Revision++;
            order.LastUpdateUtc = now;
            Employee employee = await EmployeeOfAsync(order, token).ConfigureAwait(false);
            if (caller.EmployeeId != null) order.Origin = await CheckPlaceAsync(caller, employee, token).ConfigureAwait(false);
            // Only the timing: wake tuning. Anything else changes what the order asks for.
            RetuneClassEnum change = reschedule && SameWork(before, definition) ? RetuneClassEnum.WakeTuning : RetuneClassEnum.StandingOrder;
            await CheckRetuneAsync(caller, employee, change, token).ConfigureAwait(false);
            StandingOrderRevision revision = RevisionOf(order, caller, "Updated", reason, now);
            await StoreAsync(order, expected, revision, token).ConfigureAwait(false);
            await RetunedAsync(caller, employee, change, order, token).ConfigureAwait(false);
            return order;
        }

        // A wake is Running from the moment its item is filed. While its turn still waits for a captain, its summary says so,
        // in the answer only.
        private async Task SayWaitingAsync(IEnumerable<Wake> wakes, CancellationToken token)
        {
            List<Wake> silent = wakes.Where(w => w.State == WakeStateEnum.Running && w.InboxItemId != null && w.Summary == null).ToList();
            if (silent.Count == 0) return;
            List<Turn> queued = await _Database.Turns.EnumerateByStateAsync(TurnStateEnum.Queued, 500, token).ConfigureAwait(false);
            foreach (Wake wake in silent)
            {
                Turn? turn = queued.Find(t => t.InboxItemId == wake.InboxItemId);
                if (turn?.WaitDetail != null) wake.Summary = "Waiting to start. " + turn.WaitDetail;
            }
        }


        private async Task<StandingOrder> VisibleAsync(AuthContext caller, string? id, CancellationToken token)
        {
            string? orderId = String.IsNullOrWhiteSpace(id) ? null : id.Trim();
            string? itemId = null;
            if (orderId != null && String.IsNullOrEmpty(caller.EmployeeId) && orderId.StartsWith(Constants.WakeIdPrefix, StringComparison.Ordinal))
            {
                // A Needs You item is named by the wake that raised it, and answering it answers that hold alone.
                itemId = orderId;
                orderId = (await _Database.Wakes.ReadAsync(itemId, token).ConfigureAwait(false))?.StandingOrderId;
            }

            StandingOrder? order = String.IsNullOrEmpty(orderId) ? null : await _Database.StandingOrders.ReadAsync(orderId, token).ConfigureAwait(false);
            Employee? employee = order == null ? null : await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
            if (order == null || !CanSee(caller, order.TenantId, employee)) throw new KeyNotFoundException("Standing order not found: " + id + ". List the standing orders to see their ids.");
            if (itemId != null && !String.Equals(order.HeldItemId, itemId, StringComparison.Ordinal)) throw new InvalidOperationException("Wake " + itemId + " no longer waits for an answer.");
            return order;
        }

        // What a wake raised waits for a person, or for a manager above: the employee that raised it does not answer itself.
        private static void RefuseOwnHold(AuthContext caller, StandingOrder order)
        {
            if (order.IsHeld && String.Equals(caller.EmployeeId, order.EmployeeId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Standing order " + order.Id + " waits for a person to answer what your wake raised. Report Quiet or Acted from its next wake if it cleared.");
        }

        private async Task CheckRetuneAsync(AuthContext caller, Employee employee, RetuneClassEnum change, CancellationToken token)
        {
            if (Retunes != null) await Retunes.RequireOrderChangeAsync(caller, employee, change, token).ConfigureAwait(false);
        }

        private async Task RetunedAsync(AuthContext caller, Employee employee, RetuneClassEnum change, StandingOrder order, CancellationToken token)
        {
            if (Retunes != null) await Retunes.OrderChangedAsync(caller, employee, change, order, token).ConfigureAwait(false);
        }

        private async Task AnsweredAsync(string? itemId, StandingOrder order, CancellationToken token)
        {
            if (Desk != null && !String.IsNullOrEmpty(itemId)) await Desk.WithdrawAttentionAsync(itemId, order, token).ConfigureAwait(false);
        }

        private static bool SameWork(StandingOrderDefinition a, StandingOrderDefinition b)
        {
            return a.Title == b.Title && a.Objective == b.Objective && a.Healthy == b.Healthy && a.MayDo == b.MayDo && a.EscalateTo == b.EscalateTo
                && a.Action == b.Action && a.VesselId == b.VesselId && a.Pipeline == b.Pipeline && a.WorkEmployeeId == b.WorkEmployeeId && a.WorkDuty == b.WorkDuty && a.Instructions == b.Instructions;
        }

        private async Task<StandingOrder> EditableAsync(AuthContext caller, string? id, CancellationToken token)
        {
            RefuseMission(caller);
            StandingOrder order = await VisibleAsync(caller, id, token).ConfigureAwait(false);
            Employee employee = await EmployeeOfAsync(order, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                await CheckPlaceAsync(caller, employee, token).ConfigureAwait(false);
                return order;
            }

            if (!MayAnswer(caller, order, employee))
                throw new UnauthorizedAccessException("Only the person who requested standing order " + order.Id + ", the owner of " + employee.Name + " or a tenant admin may change it.");
            return order;
        }

        private async Task<Employee> EmployeeOfAsync(StandingOrder order, CancellationToken token)
        {
            return await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("The employee of standing order " + order.Id + " is gone.");
        }

        internal async Task<Employee> FindEmployeeAsync(AuthContext caller, string idOrName, CancellationToken token)
        {
            string tenant = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            Employee? employee = await _Database.Employees.ReadAsync(idOrName, token).ConfigureAwait(false)
                ?? await EmployeeNameLookup.ReadAsync(_Database, tenant, idOrName, token).ConfigureAwait(false);
            if (employee == null || !CanSee(caller, employee.TenantId ?? Constants.DefaultTenantId, employee))
                throw new KeyNotFoundException("Employee not found: " + idOrName + ". List the employees to see their names and ids.");
            return employee;
        }

        // An employee sets orders on itself and on those below it; a person on the employees it can see.
        private async Task<StandingOrderOriginEnum> CheckPlaceAsync(AuthContext caller, Employee employee, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return StandingOrderOriginEnum.Person;
            if (String.Equals(caller.EmployeeId, employee.Id, StringComparison.Ordinal)) return StandingOrderOriginEnum.Employee;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(employee.TenantId ?? Constants.DefaultTenantId, employee.Id, token).ConfigureAwait(false);
            if (chain.Any(e => String.Equals(e.Id, caller.EmployeeId, StringComparison.Ordinal))) return StandingOrderOriginEnum.Manager;
            throw new UnauthorizedAccessException("An employee sets standing orders on itself and on the employees below it, and " + employee.Name + " is not below you.");
        }

        // The person on whose request the order is made: the person, or the person a run acts for, or else the owner of the
        // employee's root executive.
        internal async Task<string?> RequesterAsync(AuthContext caller, Employee employee, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(caller.UserId)) return caller.UserId;
            if (!String.IsNullOrEmpty(caller.LineageId))
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(caller.LineageId, token).ConfigureAwait(false);
                string? person = lineage?.People.Select(p => p.UserId).FirstOrDefault(u => !String.IsNullOrEmpty(u));
                if (person != null) return person;
            }

            Employee? root = await _Tree.ReadRootAsync(employee.TenantId ?? Constants.DefaultTenantId, employee.Id, token).ConfigureAwait(false);
            return root?.OwnerUserId ?? root?.UserId ?? employee.OwnerUserId ?? employee.UserId;
        }

        internal static bool CanSee(AuthContext caller, string tenantId, Employee? employee)
        {
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId ?? Constants.DefaultTenantId, tenantId, StringComparison.Ordinal)) return false;
            if (employee == null) return caller.IsTenantAdmin;
            if (!String.IsNullOrEmpty(caller.EmployeeId)) return true;
            return ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId);
        }

        private static void RefuseMission(AuthContext caller)
        {
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot set standing orders.");
        }

        internal static void Check(StandingOrderDefinition definition, DateTime now)
        {
            Limit(definition.Title, MaxTitleLength, "Title");
            Limit(definition.Objective, MaxFieldLength, "Objective");
            Limit(definition.Healthy, MaxFieldLength, "Healthy");
            Limit(definition.MayDo, MaxFieldLength, "MayDo");
            Limit(definition.EscalateTo, MaxFieldLength, "EscalateTo");
            Limit(definition.Instructions, MaxFieldLength, "Instructions");
            if (definition.Action == StandingOrderActionEnum.Dispatch && String.IsNullOrWhiteSpace(definition.VesselId))
                throw new ArgumentException("A Dispatch order needs VesselId: the vessel its work runs on.", "VesselId");
            StandingOrderSchedule.Check(definition, now);
        }

        private static void Limit(string? text, int max, string field)
        {
            if (text != null && text.Length > max) throw new ArgumentException(field + " is longer than " + max + " characters.", field);
        }

        // The employee or duty that a request names: checked, and the employee kept by its id.
        private async Task SettleWorkerAsync(StandingOrderDefinition definition, StandingOrderRequest request, Employee employee, string? requesterId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(request.WorkEmployee) && !request.WorkDuty.HasValue) return;
            Employee worker = await DispatchWorker.CheckAsync(_Database, employee.TenantId ?? Constants.DefaultTenantId, requesterId, employee.Id, definition.WorkEmployeeId, definition.WorkDuty, token).ConfigureAwait(false);
            if (definition.WorkEmployeeId != null) definition.WorkEmployeeId = worker.Id;
        }

        internal static StandingOrderDefinition Apply(StandingOrderDefinition definition, StandingOrderRequest request)
        {
            if (request.Title != null) definition.Title = request.Title.Trim();
            if (request.Objective != null) definition.Objective = request.Objective.Trim();
            if (request.Healthy != null) definition.Healthy = Blank(request.Healthy);
            if (request.MayDo != null) definition.MayDo = Blank(request.MayDo);
            if (request.EscalateTo != null) definition.EscalateTo = Blank(request.EscalateTo);
            if (request.Schedule.HasValue) definition.Schedule = request.Schedule.Value;
            if (request.MinIntervalMinutes.HasValue) definition.MinIntervalMinutes = request.MinIntervalMinutes.Value;
            if (request.MaxIntervalMinutes.HasValue) definition.MaxIntervalMinutes = request.MaxIntervalMinutes.Value;
            if (request.CronExpression != null) definition.CronExpression = Blank(request.CronExpression);
            if (request.TimeZone != null) definition.TimeZone = Blank(request.TimeZone);
            if (request.Action.HasValue) definition.Action = request.Action.Value;
            if (request.VesselId != null) definition.VesselId = Blank(request.VesselId);
            DispatchWorker work = new DispatchWorker(definition.Pipeline, definition.WorkEmployeeId, definition.WorkDuty);
            work.Apply(request.Pipeline, request.WorkEmployee, request.WorkDuty);
            definition.Pipeline = work.Pipeline;
            definition.WorkEmployeeId = work.Employee;
            definition.WorkDuty = work.Duty;
            if (request.Instructions != null) definition.Instructions = Blank(request.Instructions);
            if (request.CatchUp.HasValue) definition.CatchUp = request.CatchUp.Value;
            return definition;
        }

        private static string? Blank(string text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static string TitleOf(string objective)
        {
            string first = (objective ?? "").Trim().Split('\n')[0].Trim();
            return first.Length <= 80 ? first : first.Substring(0, 77) + "...";
        }

        private DateTime? FirstDue(StandingOrder order, DateTime now)
        {
            return StandingOrderSchedule.NextAfter(order, _Settings.Wakes, now, Sample());
        }

        private StandingOrderRevision RevisionOf(StandingOrder order, AuthContext caller, string change, string? reason, DateTime now)
        {
            return new StandingOrderRevision
            {
                StandingOrderId = order.Id,
                Number = order.Revision,
                TenantId = order.TenantId,
                Origin = String.IsNullOrEmpty(caller.EmployeeId) ? StandingOrderOriginEnum.Person
                    : String.Equals(caller.EmployeeId, order.EmployeeId, StringComparison.Ordinal) ? StandingOrderOriginEnum.Employee : StandingOrderOriginEnum.Manager,
                UserId = caller.UserId,
                EmployeeId = caller.EmployeeId,
                Change = change,
                Reason = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                State = order.State,
                Definition = order.Definition.Clone(),
                CreatedUtc = now
            };
        }

        private async Task StoreAsync(StandingOrder order, int expected, StandingOrderRevision revision, CancellationToken token)
        {
            if (!await _Database.StandingOrders.UpdateAsync(order, expected, revision, token).ConfigureAwait(false))
                throw new InvalidOperationException("Standing order " + order.Id + " changed while you edited it. Read it again and retry.");
            Changed(order);
        }

        private void Changed(StandingOrder order)
        {
            try
            {
                OnChanged?.Invoke(order);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "change event of " + order.Id + " failed: " + ex.Message);
            }
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        #endregion
    }
}
