namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// Standing orders, the wake scheduler and wake outcomes over one test database, on a fake clock, with recorded
    /// management turns and a recorded desk. Nothing runs a harness: a test plays the turn by binding and completing its item.
    /// </summary>
    internal sealed class WakeRig
    {
        internal AuthorityFixture Fx { get; }

        internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

        internal SettableTimeProvider Clock { get; }

        internal ArmadaSettings Settings { get; } = new ArmadaSettings();

        internal LoggingModule Logging { get; }

        internal LineageContext Lineages { get; }

        internal RecordingManagementTurns Turns { get; }

        internal RecordingWakeDesk Desk { get; } = new RecordingWakeDesk();

        internal WakeOutcomeService Outcomes { get; }

        internal WakeScheduler Scheduler { get; }

        internal StandingOrderService Orders { get; }

        internal DateTime Now => Clock.GetUtcNow().UtcDateTime;

        internal WakeRig(AuthorityFixture fx, SettableTimeProvider? clock = null)
        {
            Clock = clock ?? new SettableTimeProvider();
            Fx = fx;
            Logging = new LoggingModule();
            Logging.Settings.EnableConsole = false;
            Lineages = new LineageContext(fx.Db, Settings, Logging, () => Clock.GetUtcNow().UtcDateTime);
            Turns = new RecordingManagementTurns(fx.Db);
            Outcomes = new WakeOutcomeService(fx.Db, Settings, Logging, Clock) { Desk = Desk, Sample = () => 0 };
            Scheduler = NewScheduler("admiral:first");
            Orders = new StandingOrderService(fx.Db, Settings, Logging, Scheduler, Clock) { Sample = () => 0 };
        }

        internal WakeScheduler NewScheduler(string holder)
        {
            return new WakeScheduler(Db, Settings, Logging, Outcomes, Lineages, Clock, holder) { Turns = Turns, Sample = () => 0 };
        }

        internal Task<StandingOrder> CreateAsync(Employee employee, Action<StandingOrderRequest>? change = null)
        {
            StandingOrderRequest request = new StandingOrderRequest { EmployeeId = employee.Id, Objective = "Keep the main branch green", Healthy = "The last build passed" };
            change?.Invoke(request);
            return Orders.CreateAsync(Fx.Admin, request);
        }

        internal async Task<StandingOrder> ReadAsync(StandingOrder order)
        {
            return (await Db.StandingOrders.ReadAsync(order.Id).ConfigureAwait(false))!;
        }

        internal async Task<Wake> OpenWakeAsync(StandingOrder order)
        {
            return (await Db.Wakes.ReadOpenAsync(order.Id).ConfigureAwait(false)) ?? throw new AssertionException("no open wake of " + order.Id);
        }

        // The turn that reads a wake's item: bound to it, as the office queue does when the turn starts.
        internal async Task<Turn> TurnForAsync(Wake wake)
        {
            Turn turn = new Turn { TenantId = wake.TenantId, EmployeeId = wake.EmployeeId, ConversationId = Turns.Filed.Single(n => n.Id == wake.InboxItemId).ConversationId! };
            if (!await Db.EmployeeInbox.TryBindAsync(wake.InboxItemId!, turn.Id).ConfigureAwait(false)) throw new AssertionException("could not bind " + wake.InboxItemId);
            if (!await Db.EmployeeInbox.TryDeliverAsync(wake.InboxItemId!, turn.Id).ConfigureAwait(false)) throw new AssertionException("could not deliver " + wake.InboxItemId);
            return turn;
        }

        internal AuthContext RunFor(Turn turn, Employee employee)
        {
            AuthContext run = Fx.RunOf(employee);
            run.TurnId = turn.Id;
            return run;
        }

        // Report an outcome from the wake's turn, then end the turn as the queue does.
        internal async Task<Wake> ReportAsync(Wake wake, Employee employee, WakeOutcomeEnum outcome, string? condition = null, int? nextMinutes = null)
        {
            Turn turn = await TurnForAsync(wake).ConfigureAwait(false);
            Wake ended = await Outcomes.SubmitAsync(RunFor(turn, employee), new WakeOutcomeRequest
            {
                WakeId = wake.Id, Outcome = outcome, Summary = "Looked at " + outcome, Condition = condition, NextWakeMinutes = nextMinutes
            }).ConfigureAwait(false);
            await Db.EmployeeInbox.CompleteAsync(wake.InboxItemId!, InboxItemOutcomeEnum.Answered).ConfigureAwait(false);
            await Outcomes.OnTurnEndedAsync(turn, true).ConfigureAwait(false);
            return ended;
        }

        // End the wake's turn without an outcome.
        internal async Task EndSilentlyAsync(Wake wake, bool finished)
        {
            Turn turn = await TurnForAsync(wake).ConfigureAwait(false);
            turn.State = finished ? TurnStateEnum.Finished : TurnStateEnum.Failed;
            await Db.EmployeeInbox.CompleteAsync(wake.InboxItemId!, finished ? InboxItemOutcomeEnum.Answered : InboxItemOutcomeEnum.Failed).ConfigureAwait(false);
            await Outcomes.OnTurnEndedAsync(turn, finished).ConfigureAwait(false);
        }

        // Move the clock to an order's due instant and run a pass.
        internal async Task<WakePass> DueAsync(StandingOrder order, WakeScheduler? scheduler = null)
        {
            StandingOrder stored = await ReadAsync(order).ConfigureAwait(false);
            if (stored.NextDueUtc.HasValue && stored.NextDueUtc.Value > Now) Clock.Advance(stored.NextDueUtc.Value - Now + TimeSpan.FromSeconds(1));
            return await (scheduler ?? Scheduler).TickAsync().ConfigureAwait(false);
        }

        internal async Task<List<Wake>> WakesOfAsync(StandingOrder order)
        {
            EnumerationResult<Wake> page = await Db.Wakes.EnumeratePageAsync(new EnumerationQuery { MaxResults = 100, Order = EnumerationOrderEnum.CreatedAscending },
                ScopedEnumerationFilter.ForTenant(order.TenantId), new WakeCriteria { StandingOrderId = order.Id }).ConfigureAwait(false);
            return page.Objects;
        }
    }
}
