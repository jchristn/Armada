namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// One case for each guard (AG-7.10): the default limit of the plan, the last count that passes, the first that trips, the
    /// action and the escalation of its row, and that it does nothing when it is off.
    /// </summary>
    public sealed class LoopGuardDecisionTableSuite : IArmadaTestSuite
    {
        /// <summary>
        /// Suite id. <see cref="GuardCoverageSuite"/> reads the ids of the cases.
        /// </summary>
        public const string SuiteId = "Services.LoopGuardDecisionTable";

        // The Guards and freezes table of the plan: guard, default limits, first count past the first limit, action, escalates.
        private static readonly List<GuardExpectation> _Expected = new List<GuardExpectation>
        {
            new GuardExpectation(GuardEnum.LineageWork, "200", 201, GuardActionEnum.FreezeLineage),
            new GuardExpectation(GuardEnum.LineageAge, "7,30", 7, GuardActionEnum.FreezeLineage),
            new GuardExpectation(GuardEnum.RootsOpened, "200", 201, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.RunsPerDay, "2000", 2001, GuardActionEnum.FreezeOrganization),
            new GuardExpectation(GuardEnum.DelegationDepth, "4", 5, GuardActionEnum.Refuse, true),
            new GuardExpectation(GuardEnum.RetuneInterval, "24,10", 25, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.RetuneOscillation, "1", 1, GuardActionEnum.RequestApproval),
            new GuardExpectation(GuardEnum.ShadowReplays, "20", 21, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.TreeDepth, "5", 6, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.Span, "12", 13, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.Headcount, "50", 51, GuardActionEnum.RequestApproval),
            new GuardExpectation(GuardEnum.HireRate, "10", 11, GuardActionEnum.RequestApproval),
            new GuardExpectation(GuardEnum.HopLimit, "8", 9, GuardActionEnum.Refuse, true),
            new GuardExpectation(GuardEnum.ConsultStack, "2", 3, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.ConsultTime, "10", 10, GuardActionEnum.Stop),
            new GuardExpectation(GuardEnum.FanOutWidth, "8", 9, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.RepeatEscalation, "1", 2, GuardActionEnum.ReturnOpen),
            new GuardExpectation(GuardEnum.ReviewRounds, "2", 3, GuardActionEnum.Escalate, true),
            new GuardExpectation(GuardEnum.NoProgress, "2", 2, GuardActionEnum.Escalate, true),
            new GuardExpectation(GuardEnum.PingPong, "6", 6, GuardActionEnum.FreezeThread, true),
            new GuardExpectation(GuardEnum.ThreadSize, "200", 201, GuardActionEnum.CloseThread, true),
            new GuardExpectation(GuardEnum.SendRate, "30", 31, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.WakeRate, "12", 13, GuardActionEnum.Skip),
            new GuardExpectation(GuardEnum.EscalationServiceTime, "30", 30, GuardActionEnum.Escalate),
            new GuardExpectation(GuardEnum.ReEscalation, "2", 2, GuardActionEnum.Escalate),
            new GuardExpectation(GuardEnum.InboundPeerRate, "60,5,500", 61, GuardActionEnum.Refuse),
            new GuardExpectation(GuardEnum.ChatPostRate, "120", 121, GuardActionEnum.Skip),
            new GuardExpectation(GuardEnum.ChatReplies, "20", 21, GuardActionEnum.Skip),
            new GuardExpectation(GuardEnum.Budget, "", 0, GuardActionEnum.FreezeScope)
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = _Expected.Select(expected => new TestCaseDescriptor(SuiteId, "guard_" + expected.Guard,
                expected.Guard + " passes at its limit, trips past it with its action, and is quiet when off", ct => RowAsync(expected), tags: new List<string> { TestTags.Positive })).ToList();
            cases.Add(new TestCaseDescriptor(SuiteId, "refusal_carries_name_and_numbers", "A refusal carries the guard's name, the limit, what was used and what to do instead", ct => RefusalAsync(), tags: new List<string> { TestTags.Negative }));
            cases.Add(new TestCaseDescriptor(SuiteId, "no_limit_to_test", "A guard without a limit of its own, or a limit of another guard, is an error of the caller", ct => MisuseAsync(), tags: new List<string> { TestTags.Negative }));
            return new TestSuiteDescriptor(SuiteId, "Guard decision table", cases);
        }

        private static async Task RowAsync(GuardExpectation expected)
        {
            GuardRule rule = GuardDecisionTable.For(expected.Guard);
            AssertEqual(expected.Action, rule.Action, "action");
            AssertEqual(expected.Escalates, rule.Escalates, "escalates");
            using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
            List<GuardLimitInForce> server = fx.Lineages.Guard.Policy.Server();
            AssertEqual(expected.Limits, String.Join(",", rule.Settings.Select(s => server.Single(l => l.Setting == s).Limit)), "default limits");
            if (rule.Settings.Count == 0) return;

            // A minimum (the retune interval) trips below its limit; the caller counts what is missing.
            RecordingEscalations raised = new RecordingEscalations();
            fx.Lineages.Guard.Escalations = raised;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id).ConfigureAwait(false);
            GuardCheck check = new GuardCheck { Guard = expected.Guard, TenantId = Constants.DefaultTenantId, EmployeeId = fx.Report.Id, LineageId = lineage.Id, Used = expected.FirstTrip - 1 };
            AssertNull(await fx.Lineages.Guard.TestAsync(check).ConfigureAwait(false), "the last count that passes");
            check.Used = expected.FirstTrip;
            GuardEvent? trip = await fx.Lineages.Guard.TestAsync(check).ConfigureAwait(false);
            AssertNotNull(trip, "the first count that trips");
            AssertEqual(expected.Guard, trip!.Guard);
            AssertEqual(expected.FirstTrip, trip.Used);
            AssertEqual(expected.Escalates ? 1 : 0, raised.Trips.Count, "raised to the manager");
            GuardEvent stored = (await fx.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = expected.Guard }).ConfigureAwait(false)).Objects.Single();
            AssertEqual(expected.Escalates ? "esc_1" : null, stored.EscalationId);
            AssertEqual(lineage.Id, stored.Chain.First().Id, "the chain starts at the root");
            AssertContains(rule.Advice, stored.Detail, "says what to do");

            if (expected.Guard == GuardEnum.ReviewRounds) return; // JudgeReworkRounds has no switch; rounds are always limited.
            GuardSettingCatalog.Read(fx.Settings.Guards, rule.Settings[0]).Enabled = false;
            AssertNull(await fx.Lineages.Guard.TestAsync(check).ConfigureAwait(false), "off");
        }

        private static async Task RefusalAsync()
        {
            using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
            GuardTrippedException? refused = null;
            try
            {
                await fx.Lineages.Guard.EnforceAsync(new GuardCheck { Guard = GuardEnum.SendRate, TenantId = Constants.DefaultTenantId, EmployeeId = fx.Report.Id, Used = 31 }).ConfigureAwait(false);
            }
            catch (GuardTrippedException ex)
            {
                refused = ex;
            }

            AssertNotNull(refused, "refused");
            AssertEqual(GuardEnum.SendRate, refused!.Guard);
            AssertEqual(30L, refused.Limit);
            AssertEqual(31L, refused.Used);
            AssertContains("Wait a minute", refused.Message);
        }

        private static async Task MisuseAsync()
        {
            using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => fx.Lineages.Guard.TestAsync(new GuardCheck { Guard = GuardEnum.Budget, Used = 1 })).ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => fx.Lineages.Guard.TestAsync(new GuardCheck { Guard = GuardEnum.HopLimit, Setting = "span", Used = 1 })).ConfigureAwait(false);
        }
    }
}
