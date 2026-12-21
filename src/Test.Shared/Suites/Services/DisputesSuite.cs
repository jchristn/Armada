namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Disputes (AG-7.6): the lowest common manager for every shape of tree, one decision that binds both, and the way up.
    /// </summary>
    public sealed class DisputesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Disputes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Disputes (AG-7.6)", new List<TestCaseDescriptor>
            {
                Case("common_manager", "The lowest common manager decides, for every shape of tree, and never one of the two", TestTags.Positive, CommonManagerAsync),
                Case("decided_once", "One decision with a reason binds both, is told to both, is carried out once, and the same finding is refused afterwards", TestTags.Positive, DecidedAsync),
                Case("passed_up", "A manager that cannot decide, or does not in time, passes it up; a person cannot pass it on", TestTags.Positive, PassedUpAsync),
                Case("who_decides", "Neither side decides its own dispute, and no run or token decides for a person", TestTags.Negative, WhoAsync),
                Case("cancelled", "A finding that was settled takes its dispute with it", TestTags.Positive, CancelledAsync),
                Case("visibility", "Both sides and the holder see it", TestTags.Positive, VisibilityAsync)
            });
        }

        private static DisputeOpening Opening(Employee? author, Employee? addressee, string id = "fnd_one", string? key = "key-one")
        {
            return new DisputeOpening
            {
                FindingId = id, TenantId = EmployeeFixture.TenantA, UserId = "usr_employees_admin_a", Subject = "The retry loses the header", FindingKey = key, Blocking = true,
                Author = new DisputePosition { EmployeeId = author?.Id, Text = "The second call has no token.", Evidence = "log line 40" },
                Addressee = new DisputePosition { EmployeeId = addressee?.Id, Text = "The proxy adds it." }
            };
        }

        private static async Task CommonManagerAsync(EscalationRig rig)
        {
            AuthContext admin = rig.Fx.Employees.AdminA;
            Employee sibling = await rig.Fx.Employees.HireAsync(admin, "Sibling", rig.Fx.Director);
            Employee branch = await rig.Fx.Employees.HireAsync(admin, "Second director", rig.Fx.Vp);
            Employee cousin = await rig.Fx.Employees.HireAsync(admin, "Cousin", branch);
            ManagerLine line = new ManagerLine(rig.Db);
            async Task<string?> Holder(Employee? a, Employee? b, string? lineage = null)
            {
                Employee? forward = await line.CommonAsync(EmployeeFixture.TenantA, a?.Id, b?.Id, lineage);
                Employee? backward = await line.CommonAsync(EmployeeFixture.TenantA, b?.Id, a?.Id, lineage);
                AssertEqual(forward?.Id, backward?.Id, "it does not matter who argues first");
                return forward?.Id;
            }

            AssertEqual(rig.Fx.Director.Id, await Holder(rig.Fx.Builder, sibling), "siblings");
            AssertEqual(rig.Fx.Vp.Id, await Holder(rig.Fx.Builder, cousin), "cousins");
            AssertEqual(rig.Fx.Vp.Id, await Holder(rig.Fx.Builder, branch), "different depths");
            AssertEqual(rig.Fx.Vp.Id, await Holder(rig.Fx.Builder, rig.Fx.Director), "a manager and its report: above the manager");
            AssertNull(await Holder(rig.Fx.Vp, rig.Fx.Builder), "the root and someone below it: a person");
            AssertNull(await Holder(rig.Fx.Builder, rig.Fx.Other), "two trees: a person");
            AssertNull(await Holder(rig.Fx.Builder, null), "an unknown side: a person");
            AssertNull(await Holder(rig.Fx.Vp, rig.Fx.Vp), "an employee against itself at the root");

            // A manager that runs no turns decides nothing, so the next one above does.
            Employee director = (await rig.Db.Employees.ReadAsync(rig.Fx.Director.Id))!;
            director.Duties.Remove(DutyEnum.Manage);
            await rig.Db.Employees.UpdateAsync(director, null, null);
            AssertEqual(rig.Fx.Vp.Id, await Holder(rig.Fx.Builder, sibling), "over a manager without turns");

            // Shared employees stand in no tree; the executive that started the lineage is their manager for it.
            Employee reviewer = await rig.Fx.Employees.HireAsync(admin, "Shared reviewer");
            Employee writer = await rig.Fx.Employees.HireAsync(admin, "Shared writer");
            Lineage lineage = new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Schedule, RootEmployeeId = rig.Fx.Vp.Id };
            lineage.RootLineageId = lineage.Id;
            await rig.Db.Lineages.CreateAsync(lineage);
            AssertEqual(rig.Fx.Vp.Id, await Holder(reviewer, writer, lineage.Id), "two shared employees");
            AssertEqual(rig.Fx.Vp.Id, await Holder(reviewer, rig.Fx.Builder, lineage.Id), "a shared one and one of the organization");
            AssertNull(await Holder(reviewer, writer), "outside a lineage: a person");
        }

        private static async Task DecidedAsync(EscalationRig rig)
        {
            Employee sibling = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.AdminA, "Sibling", rig.Fx.Director);
            await rig.ManageAsync(sibling);
            Outcomes outcomes = new Outcomes();
            rig.Disputes.Outcomes = outcomes;
            List<DisputeChange> changes = new List<DisputeChange>();
            rig.Disputes.OnChanged = changes.Add;
            Dispute opened = await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, sibling));
            AssertEqual("fnd_one", opened.Id);
            AssertEqual(rig.Fx.Director.Id, opened.HolderEmployeeId);
            AssertEqual(opened.Id, (await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, sibling))).Id, "opened once");
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertContains("log line 40", note.Body);
            AssertContains("The proxy adds it.", note.Body);
            AuthContext director = rig.Fx.RunOf(rig.Fx.Director);
            await AssertThrowsAsync<ArgumentException>(() => rig.Disputes.DecideAsync(director, opened.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold }));
            Dispute decided = await rig.Disputes.DecideAsync(director, opened.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "The proxy is not on that path." });
            AssertEqual(DisputeStateEnum.Decided, decided.State);
            AssertEqual(rig.Fx.Director.Id, decided.DecidedByEmployeeId);
            AssertEqual("fnd_one", outcomes.Applied.Single().Id);
            AssertEqual(2, rig.Turns.Filed.Count(n => n.DedupeKey!.StartsWith("dispute-decided:", StringComparison.Ordinal)), "both are told");
            AssertEqual(2, changes.Count);
            AlreadyAnsweredException? refused = null;
            try { await rig.Disputes.DecideAsync(rig.Fx.Admin, opened.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "no" }); }
            catch (AlreadyAnsweredException ex) { refused = ex; }
            AssertEqual("DisputeDecided", refused?.Code, "decided once, also for a person");
            await AssertThrowsAsync<DisputeDecidedException>(() => rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, sibling)), "reopened");
            await AssertThrowsAsync<DisputeDecidedException>(() => rig.Disputes.OpenAsync(Opening(sibling, rig.Fx.Builder, "fnd_two")), "the same finding under a new id");
            await AssertThrowsAsync<DisputeDecidedException>(() => rig.Disputes.CheckNotDecidedAsync(EmployeeFixture.TenantA, null, "key-one"));
            await rig.Disputes.CheckNotDecidedAsync(EmployeeFixture.TenantA, "lin_elsewhere", "key-one");
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find("DisputeDecided"));
        }

        private static async Task PassedUpAsync(EscalationRig rig)
        {
            Employee sibling = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.AdminA, "Sibling", rig.Fx.Director);
            List<Dispute> reached = new List<Dispute>();
            rig.Disputes.OnReachedPerson = reached.Add;
            await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, sibling));
            Dispute up = await rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), "fnd_one", new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Escalate, Reason = "I hired both" });
            AssertEqual(rig.Fx.Vp.Id, up.HolderEmployeeId);
            AssertEqual(DisputeStateEnum.Open, up.State);
            AssertContains("I hired both", rig.Turns.Filed.Last().Body);
            rig.Now = rig.Now.AddMinutes(31);
            AssertEqual(1, await rig.Disputes.SweepAsync());
            AssertEqual("fnd_one", reached.Single().Id);
            rig.Now = rig.Now.AddDays(9);
            AssertEqual(0, await rig.Disputes.SweepAsync(), "a person is never timed out");
            await AssertThrowsAsync<ArgumentException>(() => rig.Disputes.DecideAsync(rig.Fx.Admin, "fnd_one", new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Escalate, Reason = "no" }));
            Dispute decided = await rig.Disputes.DecideAsync(rig.Fx.Admin, "fnd_one", new DisputeDecisionRequest { Decision = DisputeDecisionEnum.AmendPlan, Reason = "Two plans" });
            AssertEqual(rig.Fx.Admin.UserId, decided.DecidedByUserId);
        }

        private static async Task WhoAsync(EscalationRig rig)
        {
            await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, rig.Fx.Director));
            DisputeDecisionRequest decision = new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "mine" };
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), "fnd_one", decision));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Builder), "fnd_one", decision));
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Other), "fnd_one", decision));
            Dispute person = await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, rig.Fx.Vp, "fnd_top", "key-top"));
            AssertNull(person.HolderEmployeeId);
            await AssertThrowsAsync<PersonOnlyException>(() => rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Vp), "fnd_top", decision));
            await AssertThrowsAsync<PersonOnlyException>(() => rig.Disputes.DecideAsync(rig.Fx.AsToken(rig.Fx.Admin), "fnd_top", decision));
        }

        private static async Task CancelledAsync(EscalationRig rig)
        {
            await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, rig.Fx.Director));
            AssertTrue(await rig.Disputes.CancelAsync("fnd_one"));
            AssertFalse(await rig.Disputes.CancelAsync("fnd_one"));
            AssertFalse(await rig.Disputes.CancelAsync("fnd_none"));
            AssertEqual(0, await rig.Disputes.SweepAsync());
        }

        private static async Task VisibilityAsync(EscalationRig rig)
        {
            await rig.Disputes.OpenAsync(Opening(rig.Fx.Builder, rig.Fx.Director));
            foreach (Employee seen in new[] { rig.Fx.Builder, rig.Fx.Director, rig.Fx.Vp }) AssertEqual(1L, (await rig.Disputes.EnumerateAsync(rig.Fx.RunOf(seen), new EnumerationQuery())).TotalRecords, seen.Name);
            AssertEqual(0L, (await rig.Disputes.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Other), new EnumerationQuery())).TotalRecords);
            AssertEqual(1L, (await rig.Disputes.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery(), new DisputeCriteria { EmployeeId = rig.Fx.Director.Id })).TotalRecords);
            AssertEqual(0L, (await rig.Disputes.EnumerateAsync(AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA), new EnumerationQuery())).TotalRecords);
            DisputeEnumerateRequest query = new DisputeEnumerateRequest { Status = "Decided" };
            AssertEqual(0L, (await rig.Disputes.EnumerateAsync(rig.Fx.Admin, query, query.ToCriteria())).TotalRecords);
        }

        private sealed class Outcomes : IDisputeOutcomes
        {
            internal List<Dispute> Applied { get; } = new List<Dispute>();

            public Task<string?> ProblemWithAsync(Dispute dispute, DisputeDecisionEnum decision, System.Threading.CancellationToken token = default)
            {
                return Task.FromResult<string?>(null);
            }

            public Task ApplyAsync(Dispute dispute, System.Threading.CancellationToken token = default)
            {
                Applied.Add(dispute);
                return Task.CompletedTask;
            }
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EscalationRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
