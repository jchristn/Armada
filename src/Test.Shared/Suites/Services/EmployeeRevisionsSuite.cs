namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.10: every change to an employee's definition writes a revision, and a rollback writes a new one equal to an old one.
    /// </summary>
    public sealed class EmployeeRevisionsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeRevisions";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("create_writes_revision_one", "Creating an employee writes revision 1 with its author, reason, evidence, snapshot and hash", TestTags.Positive, CreateWritesRevisionOneAsync),
                Case("each_definition_field_writes_one", "A change to any part of the definition writes one revision, and a repeat of it writes none", TestTags.Positive, EachDefinitionFieldWritesOneAsync),
                Case("name_and_place_write_none", "A new name, title, manager or scope is not a change of definition", TestTags.Positive, NameAndPlaceWriteNoneAsync),
                Case("rollback_writes_a_new_revision", "A rollback writes a new revision equal to the old one and leaves the name and place alone", TestTags.Positive, RollbackWritesANewRevisionAsync),
                Case("rollback_refusals", "A rollback to the active definition, to a missing revision or onto a deleted captain is refused and writes nothing", TestTags.Negative, RollbackRefusalsAsync),
                Case("origin_is_derived", "The server derives the origin: a person, an Ask conversation a person directs, or the upgrade", TestTags.Positive, OriginIsDerivedAsync),
                Case("concurrent_writers_keep_every_change", "Writers that change different fields at once each get a revision, and no change is lost", TestTags.Reliability, ConcurrentWritersKeepEveryChangeAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employee revisions (AG-1.10)", cases);
        }

        private static async Task CreateWritesRevisionOneAsync(EmployeeFixture fx)
        {
            Employee draft = new Employee("First", "employee.judge") { Description = "Judges.", Duties = new List<DutyEnum> { DutyEnum.Judge } };
            EmployeeWriteResult created = await fx.Employees.CreateAsync(fx.AdminA, draft, new EmployeeChangeNote { Reason = "A judge was missing.", Evidence = new List<string> { "msn_1", "msn_2" } });
            EmployeeRevision revision = (await fx.Employees.ReadRevisionAsync(fx.AdminA, created.Employee!.Id, 1))!;
            AssertEqual(created.Employee.CurrentRevisionId, revision.Id);
            AssertEqual(1, revision.Number);
            AssertEqual(EmployeeRevisionStateEnum.Active, revision.State);
            AssertEqual(EmployeeRevisionOriginEnum.Person, revision.Origin);
            AssertEqual(fx.AdminA.UserId, revision.AuthorUserId);
            AssertEqual("A judge was missing.", revision.Reason);
            AssertEqual("msn_1,msn_2", String.Join(",", revision.Evidence));
            AssertEqual("Judges.", revision.Definition.Description);
            AssertEqual(DutyEnum.Judge, revision.Definition.Duties.Single());
            AssertEqual(revision.Definition.ComputeHash(), revision.ContentHash, "the stored snapshot hashes to the stored hash");
        }

        private static async Task EachDefinitionFieldWritesOneAsync(EmployeeFixture fx)
        {
            Captain captain = await fx.CaptainAsync("revision-captain");
            Employee employee = await fx.HireAsync(fx.AdminA, "Changes");
            List<EmployeeUpdateRequest> updates = new List<EmployeeUpdateRequest>
            {
                new EmployeeUpdateRequest { Description = "New" },
                new EmployeeUpdateRequest { PromptTemplateName = "employee.judge" },
                new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge, DutyEnum.Build } },
                new EmployeeUpdateRequest { DefaultCaptainId = captain.Id },
                new EmployeeUpdateRequest { CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "a" } } },
                new EmployeeUpdateRequest { Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "b" } } },
                new EmployeeUpdateRequest { SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance },
                new EmployeeUpdateRequest { PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority },
                new EmployeeUpdateRequest { PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain },
                new EmployeeUpdateRequest { FirstResponseTimeoutMs = 5000 },
                new EmployeeUpdateRequest { StageBudgetMinutes = 15 },
                new EmployeeUpdateRequest { OverrunAction = Enum.GetValues<StageOverrunActionEnum>()[0] }
            };
            int number = 1;
            foreach (EmployeeUpdateRequest update in updates)
            {
                EmployeeWriteResult changed = await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, update);
                AssertEqual(EmployeeWriteStatusEnum.Ok, changed.Status, changed.Message);
                AssertEqual(++number, changed.Revision?.Number, "one revision for the change");
                EmployeeWriteResult repeated = await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, update);
                AssertEqual(EmployeeWriteStatusEnum.Ok, repeated.Status, repeated.Message);
                AssertNull(repeated.Revision, "none for the same values again");
            }

            AssertNull((await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Judge } })).Revision, "the order of duties means nothing");
            List<EmployeeRevision> revisions = (await fx.Employees.EnumerateRevisionsAsync(fx.AdminA, employee.Id, new EnumerationQuery { MaxResults = 100 }))!.Objects;
            AssertTrue(revisions.Select(r => r.Number).SequenceEqual(Enumerable.Range(1, number).Reverse()), "numbers run without a gap, newest first");
            AssertEqual(1, revisions.Count(r => r.State == EmployeeRevisionStateEnum.Active), "one active revision");
            AssertEqual(number - 1, revisions.Count(r => r.State == EmployeeRevisionStateEnum.Superseded));
            AssertEqual((await fx.Db.Employees.ReadAsync(employee.Id))!.CurrentRevisionId, revisions[0].Id);
        }

        private static async Task NameAndPlaceWriteNoneAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            Employee employee = await fx.HireAsync(fx.AdminA, "Moves");
            EmployeeWriteResult result = await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Name = "Moved", Title = "Lead", ParentEmployeeId = root.Id, Shared = true });
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
            AssertNull(result.Revision);
            Employee read = (await fx.Db.Employees.ReadAsync(employee.Id))!;
            AssertEqual("Moved", read.Name);
            AssertEqual(root.Id, read.ParentEmployeeId);
            AssertNull(read.OwnerUserId, "an employee with a manager answers to it");
            AssertEqual(employee.CurrentRevisionId, read.CurrentRevisionId);
        }

        private static async Task RollbackWritesANewRevisionAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Rolls Back");
            await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest
            {
                Name = "Renamed", Description = "Worse", Duties = new List<DutyEnum> { DutyEnum.Lint },
                CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "x" } }
            });
            EmployeeWriteResult result = await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 1, new EmployeeChangeNote { Reason = "It got worse." });
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
            EmployeeRevision first = (await fx.Employees.ReadRevisionAsync(fx.AdminA, employee.Id, 1))!;
            EmployeeRevision second = (await fx.Employees.ReadRevisionAsync(fx.AdminA, employee.Id, 2))!;
            EmployeeRevision third = (await fx.Employees.ReadRevisionAsync(fx.AdminA, employee.Id, 3))!;
            AssertEqual(first.ContentHash, third.ContentHash, "equal content");
            AssertEqual(first.Definition.ToJson(), third.Definition.ToJson(), "equal snapshot");
            AssertEqual(first.Id, third.RestoredRevisionId);
            AssertEqual("It got worse.", third.Reason);
            AssertEqual(EmployeeRevisionStateEnum.Superseded, first.State);
            AssertEqual(EmployeeRevisionStateEnum.RolledBack, second.State);
            AssertEqual(EmployeeRevisionStateEnum.Active, third.State);
            Employee read = (await fx.Db.Employees.ReadAsync(employee.Id))!;
            AssertEqual(third.Id, read.CurrentRevisionId);
            AssertEqual(third.ContentHash, EmployeeDefinition.From(read).ComputeHash(), "the employee holds the restored definition");
            AssertEqual("Renamed", read.Name);
        }

        private static async Task RollbackRefusalsAsync(EmployeeFixture fx)
        {
            Captain captain = await fx.CaptainAsync("leaves");
            Employee employee = await fx.HireAsync(fx.AdminA, "Refused");
            await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = captain.Id } } });
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 2)).Status, "already in use");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 9)).Status, "no such revision");
            await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Ladder = new List<EmployeeCaptainPriority>() });
            await fx.Db.Captains.DeleteAsync(captain.Id);
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 2)).Status, "its captain is gone");
            AssertEqual(3L, (await fx.Employees.EnumerateRevisionsAsync(fx.AdminA, employee.Id, new EnumerationQuery()))!.TotalRecords, "nothing was written");
        }

        private static async Task OriginIsDerivedAsync(EmployeeFixture fx)
        {
            AuthContext ask = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, false, true, "Test");
            ask.AskThreadId = "ath_x";
            Employee employee = await fx.HireAsync(fx.AdminA, "Origins");
            EmployeeRevision directed = (await fx.Employees.UpdateAsync(ask, employee.Id, new EmployeeUpdateRequest { Description = "Asked for" })).Revision!;
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, directed.Origin);
            AssertNull(directed.AuthorUserId);
            AssertEqual(fx.AdminA.UserId, directed.DirectedByUserId);
            EmployeeWriteResult seeded = await fx.Employees.CreateBuiltInAsync(new Employee("Ask Armada", "employee.worker") { TenantId = EmployeeFixture.TenantA, HasOffice = true, Shared = true }, "Seeded.");
            AssertEqual(EmployeeRevisionOriginEnum.Upgrade, seeded.Revision!.Origin);
            AssertTrue(seeded.Employee!.IsBuiltIn && seeded.Employee.HasOffice, "stored as given");
            AssertNull(seeded.Employee.OwnerUserId, "a built-in root has no owner");
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.UpdateAsync(fx.AdminA, seeded.Employee.Id, new EmployeeUpdateRequest { Name = "Other" })).Status, "keeps its name");
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.RetireAsync(fx.AdminA, seeded.Employee.Id)).Status, "is not retired");
        }

        private static async Task ConcurrentWritersKeepEveryChangeAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Busy");
            List<EmployeeUpdateRequest> updates = new List<EmployeeUpdateRequest>
            {
                new EmployeeUpdateRequest { Description = "d" },
                new EmployeeUpdateRequest { PromptTemplateName = "employee.judge" },
                new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge } },
                new EmployeeUpdateRequest { CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "a" } } },
                new EmployeeUpdateRequest { Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "b" } } },
                new EmployeeUpdateRequest { FirstResponseTimeoutMs = 5000 },
                new EmployeeUpdateRequest { StageBudgetMinutes = 15 },
                new EmployeeUpdateRequest { Title = "t" }
            };
            EmployeeWriteResult[] results = await Task.WhenAll(updates.Select(u => Task.Run(() => fx.Employees.UpdateAsync(fx.AdminA, employee.Id, u))));
            AssertTrue(results.All(r => r.Status == EmployeeWriteStatusEnum.Ok), "every writer succeeds: " + String.Join("; ", results.Select(r => r.Message)));
            Employee read = (await fx.Db.Employees.ReadAsync(employee.Id))!;
            AssertEqual("d", read.Description);
            AssertEqual("employee.judge", read.PromptTemplateName);
            AssertEqual(DutyEnum.Judge, read.Duties.Single());
            AssertEqual("a", read.CaptainPriorities.Single().Model);
            AssertEqual("b", read.Ladder.Single().Model);
            AssertEqual(5000, read.FirstResponseTimeoutMs);
            AssertEqual(15, read.StageBudgetMinutes);
            AssertEqual("t", read.Title);
            List<EmployeeRevision> revisions = (await fx.Employees.EnumerateRevisionsAsync(fx.AdminA, employee.Id, new EnumerationQuery { MaxResults = 100, Order = EnumerationOrderEnum.CreatedAscending }))!.Objects;
            AssertTrue(revisions.Select(r => r.Number).SequenceEqual(Enumerable.Range(1, 8)), "seven definition changes after the first: " + String.Join(",", revisions.Select(r => r.Number)));
            AssertEqual(EmployeeRevisionStateEnum.Active, revisions[7].State);
            AssertEqual(1, revisions.Count(r => r.State == EmployeeRevisionStateEnum.Active));
            AssertEqual(revisions[7].ContentHash, EmployeeDefinition.From(read).ComputeHash(), "the last revision is the employee");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
