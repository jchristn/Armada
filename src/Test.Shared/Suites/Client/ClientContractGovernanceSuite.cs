namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Live contract of the clients for guards, budgets, escalations, disputes, retrospectives and dismissed notices (AG-7.22).
    /// </summary>
    public sealed class ClientContractGovernanceSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractGovernance";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "guards", "A limit is set, read, explained and cleared, and the trips are listed", GuardsAsync),
                ClientContract.Case(Suite, this, "budgets", "A budget is set, listed, read and cleared, and a warning is dismissed", BudgetsAsync),
                ClientContract.Case(Suite, this, "escalations", "An escalation is listed, read and answered, and only its holder passes it up", EscalationsAsync),
                ClientContract.Case(Suite, this, "disputes", "A dispute is listed, read and decided once", DisputesAsync),
                ClientContract.Case(Suite, this, "settle_and_retrospective", "A freeze is settled, and a lineage's retrospective is read", SettleAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: guards, budgets, escalations and disputes", cases: cases);
        }

        private static async Task GuardsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            using ArmadaClient person = Person(fx);
            AssertEqual(GuardLimitScopeEnum.Tenant, (await person.Guards.SetAsync(new GuardSetRequest { Setting = "span", Limit = 11 }))!.Scope);
            AssertEqual(11L, (await c.Guards.GetAsync())!.Set.Single(l => l.Setting == "span").Limit);
            AssertEqual(11L, (await c.Guards.ExplainAsync("Span"))!.Guards.Single().Limits.Single().Limit);
            AssertEqual(12L, (await person.Guards.ClearAsync("span"))!.Limit);
            AssertEqual(0, (await c.Guards.EnumerateEventsAsync(new GuardEventEnumerateRequest { Guard = GuardEnum.Span }))!.Objects.Count);
        }

        private static async Task BudgetsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            using ArmadaClient person = Person(fx);
            BudgetRequest request = new BudgetRequest { Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Tokens, Period = BudgetPeriodEnum.Month, Limit = 1000000000, Action = BudgetActionEnum.Warn };
            Budget budget = (await person.Budgets.SetAsync(request))!;
            AssertTrue((await c.Budgets.EnumerateAsync(new BudgetEnumerateRequest { Scope = BudgetScopeEnum.Tenant }))!.Objects.Any(b => b.Id == budget.Id), "listed");
            AssertEqual(1000000000m, (await c.Budgets.GetAsync(budget.Id))!.Limit);
            InboxDismissResult dismissed = (await person.Inbox.DismissAsync(new InboxDismissRequest { Ids = new List<string> { budget.Id } }))!;
            AssertEqual(0, dismissed.Dismissed.Count, "nothing to dismiss: it has not warned");
            AssertEqual(budget.Id, (await person.Budgets.ClearAsync(budget.Id))!.Id);
            await ClientContract.ExpectErrorAsync(() => c.Budgets.GetAsync(budget.Id), "cleared", 404, 404);
        }

        private static async Task EscalationsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            using ArmadaClient person = Person(fx);
            Escalation open = new Escalation { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Question = "Which port?", QuestionKey = ClientContract.Suffix(), Options = new List<EscalationOption> { new EscalationOption { Label = "8080" }, new EscalationOption { Label = "9090" } } };
            await fx.Server.Database!.Escalations.CreateAsync(open, new EscalationStep());
            AssertTrue((await c.Escalations.EnumerateAsync(new EscalationEnumerateRequest { Status = "Open" }))!.Objects.Any(e => e.Id == open.Id), "listed");
            AssertEqual("Which port?", (await c.Escalations.GetAsync(open.Id))!.Escalation.Question);
            await ClientContract.ExpectErrorAsync(() => person.Escalations.PassUpAsync(open.Id, new EscalationPassUpRequest { Reason = "not mine" }), "only an employee that holds it passes it up", 400, 409);
            AssertEqual(EscalationStateEnum.Answered, (await person.Escalations.AnswerAsync(open.Id, new EscalationAnswerRequest { Option = 2 }))!.State);
            await ClientContract.ExpectErrorAsync(() => c.Escalations.GetAsync("esc_missing"), "missing escalation", 404, 404);
        }

        private static async Task DisputesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            using ArmadaClient person = Person(fx);
            string id = "fnd_" + ClientContract.Suffix() + ClientContract.Suffix();
            await fx.Server.Components.Disputes!.OpenAsync(new DisputeOpening
            {
                FindingId = id, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Subject = "No test",
                Author = new DisputePosition { Text = "There is none." }, Addressee = new DisputePosition { Text = "It is covered." }
            });
            AssertTrue((await c.Disputes.EnumerateAsync(new DisputeEnumerateRequest { Status = "Open" }))!.Objects.Any(d => d.Id == id), "listed");
            AssertEqual("No test", (await c.Disputes.GetAsync(id))!.Subject);
            DisputeDecisionRequest decision = new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "Add one." };
            AssertEqual(DisputeDecisionEnum.Uphold, (await person.Disputes.DecideAsync(id, decision))!.Decision);
            await ClientContract.ExpectErrorAsync(() => person.Disputes.DecideAsync(id, decision), "decided once", 409, 409);
        }

        private static async Task SettleAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Mission mission = (await c.Missions.CreateAsync(new Mission("settled " + ClientContract.Suffix(), "work")))!;
            LineageRetrospective soFar = (await c.Lineages.GetRetrospectiveAsync(mission.LineageId!))!;
            AssertEqual(1L, soFar.Missions);
            AssertFalse(soFar.Final, "the lineage is open");
            Freeze freeze = (await c.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = mission.LineageId, Reason = "by hand" }))!.Freeze;
            AssertEqual(FreezeStateEnum.Released, (await c.Freezes.SettleAsync(freeze.Id, new FreezeReleaseRequest { Reason = "seen" }))!.State);
            await c.Missions.DeleteAsync(mission.Id);
            await c.Lineages.CloseAsync(mission.LineageId!);
        }

        private static ArmadaClient Person(E2EServerFixture fx)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { Token = fx.Admin.Session, AskPassword = token => Task.FromResult<string?>(TestAdmin.Password) });
        }
    }
}
