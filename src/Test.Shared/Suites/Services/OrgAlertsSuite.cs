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
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The alerts of an organization (AG-9.11): each rule raises one alert while its condition holds, the alert lies in Needs You of
    /// the people above the employee, and it clears by itself. Also the trace context a lineage keeps (AG-9.7).
    /// </summary>
    public sealed class OrgAlertsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OrgAlerts";
        private const string Tenant = EmployeeFixture.TenantA;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Alerts of an organization (AG-9.11)", new List<TestCaseDescriptor>
            {
                Case("escalation_waits", "A question that waits a day for a person raises one alert, in Needs You of who may see it, until it is answered", TestTags.Positive, EscalationAsync),
                Case("guard_repeats", "The same guard stopping an employee three times in a week raises an alert; two times, or three guards, do not", TestTags.Positive, GuardAsync),
                Case("first_pass_fell", "A first-pass rate below the interval of the month before raises an alert with both fractions; few results raise none", TestTags.Positive, FirstPassAsync),
                Case("span_limit", "A manager at the span limit raises an alert", TestTags.Positive, SpanAsync),
                Case("sweep_interval", "The sweep evaluates once in a quarter of an hour", TestTags.Negative, SweepAsync),
                Case("trace_parent_first_wins", "The trace context of a lineage is stored once, and the first one wins", TestTags.Positive, TraceParentAsync)
            });
        }

        private static async Task EscalationAsync(EscalationRig rig)
        {
            OrgAlertService alerts = Alerts(rig);
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Vp), new EscalateRequest { Question = "May we spend more on marzipan?" });
            AssertEqual(0, (await alerts.EvaluateAsync(Tenant, raised.HeldSinceUtc.AddHours(23))).Count, "not a day yet");
            OrgAlert alert = (await alerts.EvaluateAsync(Tenant, raised.HeldSinceUtc.AddHours(25))).Single();
            AssertEqual(OrgAlertRuleEnum.EscalationWaiting, alert.Rule);
            AssertEqual(raised.Id, alert.EscalationId);
            AssertEqual(rig.Fx.Vp.Id, alert.ExecutiveId, "the executive it is under");
            OrgAlert again = (await alerts.EvaluateAsync(Tenant, raised.HeldSinceUtc.AddHours(49))).Single();
            AssertEqual(alert.RaisedUtc, again.RaisedUtc, "still the same alert");
            AssertEqual(2L, again.Numerator, "two days by now");

            InboxItem item = (await ItemsAsync(rig, rig.Fx.Admin)).Single();
            AssertContains(rig.Fx.Vp.Name, item.Title);
            AssertFalse((item.Title + item.Detail).Contains("marzipan", StringComparison.Ordinal), "it names the question and does not quote it");
            AssertEqual(InboxTierEnum.Notice, item.Tier);
            AssertEqual("/inbox?item=" + raised.Id, item.Href);
            AssertEqual(0, (await ItemsAsync(rig, AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA))).Count, "a person with no part in the office");
            AssertEqual(0, (await ItemsAsync(rig, rig.Fx.Employees.AdminB)).Count, "another tenant");
            AssertEqual(0, (await ItemsAsync(rig, rig.Fx.RunOf(rig.Fx.Vp))).Count, "a run");

            await rig.Escalations.AnswerAsync(rig.Fx.Admin, raised.Id, new EscalationAnswerRequest { Answer = "Yes" });
            AssertEqual(0, (await alerts.EvaluateAsync(Tenant, raised.HeldSinceUtc.AddHours(50))).Count, "answered");
            AssertEqual(OrgAlertStatusEnum.Resolved, (await rig.Db.OrgAlerts.ReadByKeyAsync(alert.Key()))!.Status);
            AssertEqual(0, (await ItemsAsync(rig, rig.Fx.Admin)).Count, "and gone from Needs You");
        }

        private static async Task GuardAsync(EscalationRig rig)
        {
            OrgAlertService alerts = Alerts(rig);
            DateTime now = DateTime.UtcNow;
            await TripAsync(rig, GuardEnum.LineageWork, 2);
            await TripAsync(rig, GuardEnum.HopLimit, 2);
            AssertEqual(0, (await alerts.EvaluateAsync(Tenant, now.AddMinutes(1))).Count, "each twice");
            await TripAsync(rig, GuardEnum.LineageWork, 1);
            OrgAlert alert = (await alerts.EvaluateAsync(Tenant, now.AddMinutes(2))).Single();
            AssertEqual("GuardRepeated LineageWork 3", alert.Rule + " " + alert.Guard + " " + alert.Numerator);
            AssertEqual(rig.Fx.Builder.Id, alert.EmployeeId);
            AssertEqual(rig.Fx.Vp.Id, alert.ExecutiveId);
            AssertEqual("/employees/" + rig.Fx.Builder.Id, (await ItemsAsync(rig, rig.Fx.Admin)).Single().Href);
            AssertEqual(0, (await alerts.EvaluateAsync(Tenant, now.AddDays(8))).Count, "a week later they are out of the window");
        }

        private static async Task FirstPassAsync(EscalationRig rig)
        {
            OrgAlertService alerts = Alerts(rig);
            DateTime now = DateTime.UtcNow;
            await OutcomesAsync(rig, now.AddDays(-45), 20, 19);
            await OutcomesAsync(rig, now.AddDays(-5), 7, 1);
            AssertEqual(0, (await alerts.EvaluateAsync(Tenant, now)).Count, "seven results say too little");
            await OutcomesAsync(rig, now.AddDays(-4), 3, 1);
            OrgAlert alert = (await alerts.EvaluateAsync(Tenant, now)).Single();
            AssertEqual("FirstPassFell 2/10 19/20", alert.Rule + " " + alert.Numerator + "/" + alert.Denominator + " " + alert.PreviousNumerator + "/" + alert.PreviousDenominator);
            InboxItem item = (await ItemsAsync(rig, rig.Fx.Admin)).Single();
            foreach (string number in new[] { "2", "10", "19", "20" }) AssertContains(number, item.Detail);
            AssertFalse(item.Detail.Contains('{', StringComparison.Ordinal), "every value is filled in: " + item.Detail);
        }

        private static async Task SpanAsync(EscalationRig rig)
        {
            OrgAlertService narrow = new OrgAlertService(rig.Db, new ArmadaSettings { Guards = new GuardSettings { Span = new GuardLimitSettings(1) } }, rig.Logging);
            List<OrgAlert> found = await narrow.EvaluateAsync(Tenant, DateTime.UtcNow);
            AssertTrue(found.Count > 0 && found.All(a => a.Rule == OrgAlertRuleEnum.SpanLimit && a.Numerator >= a.Denominator && a.Denominator == 1), "managers at the limit: " + found.Count);
            AssertTrue(found.Any(a => a.EmployeeId == rig.Fx.Vp.Id), "the one with a report");
            AssertFalse(found.Any(a => a.EmployeeId == rig.Fx.Builder.Id), "the one without");
            AssertEqual(0, (await Alerts(rig).EvaluateAsync(Tenant, DateTime.UtcNow)).Count, "under the default limit");
        }

        private static async Task SweepAsync(EscalationRig rig)
        {
            OrgAlertService alerts = Alerts(rig);
            DateTime now = DateTime.UtcNow;
            AssertTrue(await alerts.SweepAsync(now));
            AssertFalse(await alerts.SweepAsync(now.AddMinutes(14)));
            AssertTrue(await alerts.SweepAsync(now.AddMinutes(15)));
        }

        private static async Task TraceParentAsync(EscalationRig rig)
        {
            const string first = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";
            const string second = "00-1af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";
            Lineage lineage = await rig.Db.Lineages.CreateAsync(new Lineage { TenantId = Tenant });
            AssertNull(lineage.TraceParent);
            AssertEqual(first, await rig.Db.Lineages.SetTraceParentAsync(lineage.Id, first));
            AssertEqual(first, await rig.Db.Lineages.SetTraceParentAsync(lineage.Id, second), "the one that is stored");
            AssertEqual(first, (await rig.Db.Lineages.ReadAsync(lineage.Id))!.TraceParent);
        }

        private static OrgAlertService Alerts(EscalationRig rig)
        {
            return new OrgAlertService(rig.Db, rig.Settings, rig.Logging);
        }

        private static async Task<List<InboxItem>> ItemsAsync(EscalationRig rig, AuthContext caller)
        {
            return (await new InboxService(rig.Db, rig.Logging, rig.Settings).EnumerateAsync(caller, new EnumerationQuery { MaxResults = 100 })).Objects.Where(i => i.Kind == InboxItemKinds.OrgAlert).ToList();
        }

        private static async Task TripAsync(EscalationRig rig, GuardEnum guard, int times)
        {
            for (int i = 0; i < times; i++)
                await rig.Db.GuardEvents.CreateAsync(new GuardEvent { TenantId = Tenant, Guard = guard, Action = GuardActionEnum.FreezeLineage, EmployeeId = rig.Fx.Builder.Id, Limit = 1, Used = 2, Detail = "x" });
        }

        private static async Task OutcomesAsync(EscalationRig rig, DateTime endedUtc, int count, int passed)
        {
            for (int i = 0; i < count; i++)
            {
                string mission = "msn_" + Guid.NewGuid().ToString("N");
                if (i >= passed) await OutcomeAsync(rig, mission, endedUtc.AddMinutes(-20), 1, false);
                await OutcomeAsync(rig, mission, endedUtc, i < passed ? 1 : 2, true);
            }
        }

        private static Task OutcomeAsync(EscalationRig rig, string missionId, DateTime endedUtc, int attempt, bool pass)
        {
            return rig.Db.StageOutcomes.CreateAsync(new StageOutcome
            {
                TenantId = Tenant, MissionId = missionId, EmployeeId = rig.Fx.Builder.Id, EmployeeName = rig.Fx.Builder.Name, Duty = DutyEnum.Build, CaptainId = "cpt_a",
                Runtime = AgentRuntimeEnum.ClaudeCode, Attempt = attempt, Disposition = pass ? StageDispositionEnum.Completed : StageDispositionEnum.Failed, FailureKind = pass ? null : MissionFailureKindEnum.NoOp,
                StageCheckStatus = pass ? StageCheckStatusEnum.Passed : StageCheckStatusEnum.Failed, CaptainTier = CaptainTierEnum.Economy, SizeBand = SizeBandEnum.Small,
                StartedUtc = endedUtc.AddMinutes(-10), EndedUtc = endedUtc, CreatedUtc = endedUtc
            });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EscalationRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async _ =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, new List<string> { tag });
        }
    }
}
