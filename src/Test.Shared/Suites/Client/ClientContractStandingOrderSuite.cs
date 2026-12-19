namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for standing orders and wakes (AG-5.5, AG-5.6). The order dispatches, so
    /// its wake runs no harness: the executive has no Dispatch, and the wake ends Failed with the reason.
    /// </summary>
    public sealed class ClientContractStandingOrderSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractStandingOrders";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "order_lifecycle", "An order is set, listed, read, changed, woken, paused and resumed, with its revisions and wakes", LifecycleAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: standing orders and wakes", cases: cases);
        }

        private static async Task LifecycleAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Conversation thread = (await c.Conversations.CreateAsync(new ConversationCreateRequest { Title = "orders " + ClientContract.Suffix() }))!;
            string employeeId = thread.EmployeeId!;
            StandingOrder order = (await c.StandingOrders.CreateAsync(new StandingOrderRequest
            {
                EmployeeId = employeeId, Objective = "Rebuild the cache", Action = StandingOrderActionEnum.Dispatch, VesselId = "vsl_contract_missing", MinIntervalMinutes = 60
            }))!;
            AssertStartsWith("sor_", order.Id, "id prefix");
            AssertEqual(StandingOrderStateEnum.Active, order.State);
            AssertTrue((await c.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { EmployeeId = employeeId, Action = StandingOrderActionEnum.Dispatch }))!.Objects.Any(o => o.Id == order.Id), "listed");
            StandingOrderDetail detail = (await c.StandingOrders.GetAsync(order.Id))!;
            AssertEqual(60, detail.Order.CurrentIntervalMinutes);
            AssertEqual(2, (await c.StandingOrders.UpdateAsync(order.Id, new StandingOrderRequest { Healthy = "The cache is warm", Reason = "say what fine looks like" }))!.Revision);

            Wake wake = (await c.StandingOrders.WakeAsync(order.Id, "now"))!;
            AssertStartsWith("wak_", wake.Id, "wake prefix");
            AssertEqual(WakeSourceEnum.Manual, wake.Source);
            DateTime until = DateTime.UtcNow.AddSeconds(30);
            while (wake.State != WakeStateEnum.Ended && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
                wake = (await c.Wakes.GetAsync(wake.Id))!;
            }

            AssertEqual(WakeStateEnum.Ended, wake.State, "the wake ends");
            AssertEqual(WakeOutcomeEnum.Failed, wake.Outcome, wake.Summary);
            AssertEqual(wake.Id, (await c.Wakes.EnumerateAsync(new WakeEnumerateRequest { StandingOrderId = order.Id, Outcome = WakeOutcomeEnum.Failed }))!.Objects.Single().Id);

            AssertEqual(StandingOrderStateEnum.Paused, (await c.StandingOrders.PauseAsync(order.Id, "quiet week"))!.State);
            AssertEqual(StandingOrderStateEnum.Active, (await c.StandingOrders.ResumeAsync(order.Id, "back"))!.State);
            List<StandingOrderRevision> revisions = (await c.StandingOrders.EnumerateRevisionsAsync(order.Id))!.Objects;
            AssertEqual("Resumed", revisions[0].Change, "newest first");
            AssertEqual(4, revisions.Count);

            Wake later = (await c.Wakes.ScheduleAsync(new ScheduleWakeRequest { EmployeeId = employeeId, Note = "Look at the cache again", AfterMinutes = 30 }))!;
            AssertEqual(WakeStateEnum.Waiting, later.State, "it waits");
            NextWake next = (await c.Wakes.GetNextAsync(employeeId))!;
            AssertEqual(later.Id, next.WakeId, "the one-time wake comes before the hourly order");
            AssertEqual(WakeStateEnum.Ended, (await c.Wakes.CancelAsync(later.Id))!.State, "cancelled");
            AssertNotEqual(later.Id, (await c.Wakes.GetNextAsync(employeeId))!.WakeId, "and no longer next");

            await ClientContract.ExpectErrorAsync(() => c.StandingOrders.GetAsync("sor_missing"), "missing order", 404, 404);
            await ClientContract.ExpectErrorAsync(() => c.Wakes.GetAsync("wak_missing"), "missing wake", 404, 404);
            await ClientContract.ExpectErrorAsync(() => c.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = employeeId, Objective = "x", MinIntervalMinutes = 1 }), "under the floor", 400, 400);
        }
    }
}
