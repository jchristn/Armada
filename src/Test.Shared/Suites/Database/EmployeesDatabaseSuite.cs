namespace Test.Shared.Suites.Database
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
    /// AG-1.1: employees, their child rows and the columns that refer to them, on the configured provider.
    /// </summary>
    public sealed class EmployeesDatabaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.Employees";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("every_field_roundtrips", "Every column and child row of an employee reads back as written", TestTags.Positive, EveryFieldRoundtripsAsync),
                Case("update_replaces_child_rows", "An update replaces the duties, priorities and rungs and keeps the creator", TestTags.Positive, UpdateReplacesChildRowsAsync),
                Case("stale_write_changes_nothing", "A write prepared from an older read is not made, with or without a revision", TestTags.Negative, StaleWriteChangesNothingAsync),
                Case("names_unique_per_tenant", "A name is taken once per tenant, also under concurrent writers, and is free in another tenant", TestTags.Negative, NamesUniquePerTenantAsync),
                Case("tenants_are_isolated", "Reads, lists, trees and revisions of one tenant never show the other's employees", TestTags.Negative, TenantsAreIsolatedAsync),
                Case("user_scope_applies", "A person sees tenant-wide employees and their own, and changes only their own", TestTags.Negative, UserScopeAppliesAsync),
                Case("server_owned_fields", "Create ignores what a caller claims about flags, status, exposure and authorship, and refuses a bad definition", TestTags.Negative, ServerOwnedFieldsAsync),
                Case("criteria_and_paging", "Criteria and pages are counted and cut in the database", TestTags.Positive, CriteriaAndPagingAsync),
                Case("mission_records_employee_and_revision", "A mission stores its employee and the revision it ran under, on create and on update", TestTags.Positive, MissionRecordsEmployeeAndRevisionAsync),
                Case("tenant_purge_removes_every_row", "Purging a tenant removes its employees, child rows and revisions and leaves the other tenant's", TestTags.Positive, TenantPurgeRemovesEveryRowAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employees (AG-1.1)", cases);
        }

        private static async Task EveryFieldRoundtripsAsync(EmployeeFixture fx)
        {
            Captain captain = await fx.CaptainAsync("roundtrip-captain");
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            DateTime at = new DateTime(2026, 12, 1, 10, 30, 15, DateTimeKind.Utc);
            Employee employee = new Employee("Everything", "employee.judge")
            {
                TenantId = EmployeeFixture.TenantA,
                UserId = fx.UserA.UserId,
                Scope = ScopeEnum.UserSpecific,
                Title = "Reviewer",
                Description = "Reads the work of others.",
                ParentEmployeeId = root.Id,
                OwnerUserId = fx.AdminA.UserId,
                CreatedByEmployeeId = root.Id,
                CreatedByUserId = fx.AdminA.UserId,
                Status = EmployeeStatusEnum.Frozen,
                Shared = true,
                HasOffice = true,
                IsBuiltIn = true,
                RuntimeKind = EmployeeRuntimeKindEnum.Remote,
                Exposure = EmployeeExposureEnum.Public,
                Duties = new List<DutyEnum> { DutyEnum.Judge, DutyEnum.Plan },
                DefaultCaptainId = captain.Id,
                CaptainPriorities = new List<EmployeeCaptainPriority>
                {
                    new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "local", Model = "m-1" },
                    new EmployeeCaptainPriority { MinimumTier = Enum.GetValues<CaptainTierEnum>().Last() }
                },
                Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = captain.Id }, new EmployeeCaptainPriority { LoginId = "rlg_x" } },
                SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority,
                PriorityExhaustion = Enum.GetValues<EmployeePriorityExhaustionEnum>().Last(),
                FirstResponseTimeoutMs = 5000,
                StageBudgetMinutes = 30,
                OverrunAction = Enum.GetValues<StageOverrunActionEnum>().Last(),
                CreatedUtc = at
            };
            await fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);

            foreach (Employee? read in new[]
            {
                await fx.Db.Employees.ReadAsync(employee.Id),
                await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Everything"),
                (await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Single(e => e.Id == employee.Id)
            })
            {
                AssertNotNull(read, "employee reloads");
                AssertStartsWith("emp_", read!.Id);
                AssertEqual(EmployeeFixture.TenantA, read.TenantId);
                AssertEqual(fx.UserA.UserId, read.UserId);
                AssertEqual(ScopeEnum.UserSpecific, read.Scope);
                AssertEqual("Reviewer", read.Title);
                AssertEqual(root.Id, read.ParentEmployeeId);
                AssertEqual(fx.AdminA.UserId, read.OwnerUserId);
                AssertEqual(root.Id, read.CreatedByEmployeeId);
                AssertEqual(fx.AdminA.UserId, read.CreatedByUserId);
                AssertEqual(EmployeeStatusEnum.Frozen, read.Status);
                AssertTrue(read.Shared && read.HasOffice && read.IsBuiltIn, "flags");
                AssertEqual(EmployeeRuntimeKindEnum.Remote, read.RuntimeKind);
                AssertEqual(EmployeeExposureEnum.Public, read.Exposure);
                AssertStartsWith("erv_", read.CurrentRevisionId!);
                AssertTrue(read.Duties.SequenceEqual(new[] { DutyEnum.Plan, DutyEnum.Judge }), "duties in declared order");
                AssertEqual(2, read.CaptainPriorities.Count, "priorities");
                AssertEqual("local", read.CaptainPriorities[0].Endpoint, "priority order");
                AssertEqual("rlg_x", read.Ladder[1].LoginId, "rung order");
                AssertEqual(EmployeeDefinition.From(employee).ComputeHash(), EmployeeDefinition.From(read).ComputeHash(), "the whole definition");
                AssertEqual(at, read.CreatedUtc);
            }
        }

        private static async Task UpdateReplacesChildRowsAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Changing");
            employee.Duties = new List<DutyEnum> { DutyEnum.Test };
            employee.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "a" }, new EmployeeCaptainPriority { Model = "b" } };
            AssertTrue(await fx.Db.Employees.UpdateAsync(employee, null, null), "first update");
            employee.CaptainPriorities.RemoveAt(0);
            AssertTrue(await fx.Db.Employees.UpdateAsync(employee, null, null), "second update with the same object");
            Employee read = (await fx.Db.Employees.ReadAsync(employee.Id))!;
            AssertEqual("b", read.CaptainPriorities.Single().Model);
            AssertEqual(DutyEnum.Test, read.Duties.Single());
            AssertEqual(fx.AdminA.UserId, read.CreatedByUserId);
        }

        private static async Task StaleWriteChangesNothingAsync(EmployeeFixture fx)
        {
            Employee first = await fx.HireAsync(fx.AdminA, "Raced");
            Employee second = (await fx.Db.Employees.ReadAsync(first.Id))!;
            first.Title = "First";
            AssertTrue(await fx.Db.Employees.UpdateAsync(first, null, null), "first writer");
            second.Description = "Second";
            AssertFalse(await fx.Db.Employees.UpdateAsync(second, new EmployeeRevision(second, EmployeeRevisionOriginEnum.Person), null), "second writer is told");
            AssertFalse(await fx.Db.Employees.RetireAsync(second, null, null), "a stale retire as well");
            Employee read = (await fx.Db.Employees.ReadAsync(first.Id))!;
            AssertEqual("First", read.Title);
            AssertNull(read.Description, "nothing of the second write");
            AssertEqual(1L, (await fx.Db.EmployeeRevisions.EnumerateAsync(EmployeeFixture.TenantA, first.Id, new EnumerationQuery())).TotalRecords, "no revision either");
        }

        private static async Task NamesUniquePerTenantAsync(EmployeeFixture fx)
        {
            await fx.HireAsync(fx.AdminA, "Worker");
            await fx.HireAsync(fx.AdminB, "Worker");
            await AssertThrowsAsync<DuplicateEntityException>(() => fx.HireAsync(fx.AdminA, "Worker"));
            int created = 0;
            int refused = 0;
            await Task.WhenAll(Enumerable.Range(0, 8).Select(async i =>
            {
                try
                {
                    await fx.HireAsync(fx.AdminA, "Contested");
                    System.Threading.Interlocked.Increment(ref created);
                }
                catch (DuplicateEntityException)
                {
                    System.Threading.Interlocked.Increment(ref refused);
                }
            }));
            AssertEqual(1, created, "one writer wins");
            AssertEqual(7, refused, "the others are told the name is taken");
        }

        private static async Task TenantsAreIsolatedAsync(EmployeeFixture fx)
        {
            Employee a = await fx.HireAsync(fx.AdminA, "Only A");
            AssertNull(await fx.Db.Employees.ReadAsync(EmployeeFixture.TenantB, a.Id), "read by id");
            AssertNull(await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantB, "Only A"), "read by name");
            AssertEqual(0, (await fx.Db.Employees.EnumerateSubtreeAsync(EmployeeFixture.TenantB, a.Id)).Count, "subtree");
            AssertEqual(0, (await fx.Db.Employees.EnumerateChainAsync(EmployeeFixture.TenantB, a.Id)).Count, "chain");
            AssertNull(await fx.Db.EmployeeRevisions.ReadAsync(EmployeeFixture.TenantB, a.CurrentRevisionId!), "revision");
            AssertNull(await fx.Db.EmployeeRevisions.ReadByNumberAsync(EmployeeFixture.TenantB, a.Id, 1), "revision by number");
            AssertEqual(0L, (await fx.Db.EmployeeRevisions.EnumerateAsync(EmployeeFixture.TenantB, a.Id, new EnumerationQuery())).TotalRecords, "revisions");
            AssertEqual(0L, (await fx.Employees.EnumerateAsync(fx.AdminB, new EnumerationQuery())).TotalRecords, "list");
            AssertNull(await fx.Employees.ReadAsync(fx.AdminB, a.Id), "service read");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Employees.UpdateAsync(fx.AdminB, a.Id, new EmployeeUpdateRequest { Title = "Mine" })).Status, "service update");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Employees.RetireAsync(fx.AdminB, a.Id)).Status, "service retire");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Employees.RollbackAsync(fx.AdminB, a.Id, 1)).Status, "service rollback");
        }

        private static async Task UserScopeAppliesAsync(EmployeeFixture fx)
        {
            Employee wide = await fx.HireAsync(fx.AdminA, "Wide");
            Employee own = await fx.HireAsync(fx.UserA, "Own");
            AssertEqual(ScopeEnum.UserSpecific, own.Scope, "a person who is no admin creates user-specific employees");
            AssertNull(await fx.Employees.ReadAsync(fx.OtherA, own.Id), "hidden from another person");
            AssertEqual(2L, (await fx.Employees.EnumerateAsync(fx.UserA, new EnumerationQuery())).TotalRecords);
            AssertEqual(1L, (await fx.Employees.EnumerateAsync(fx.OtherA, new EnumerationQuery())).TotalRecords);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Employees.UpdateAsync(fx.UserA, wide.Id, new EmployeeUpdateRequest { Title = "No" })).Status);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Employees.RetireAsync(fx.UserA, wide.Id)).Status);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Employees.UpdateAsync(fx.UserA, own.Id, new EmployeeUpdateRequest { Shared = true })).Status);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.UpdateAsync(fx.UserA, own.Id, new EmployeeUpdateRequest { Title = "Yes" })).Status);
            AuthContext mission = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, false, true, "Test");
            mission.MissionId = "msn_x";
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Employees.UpdateAsync(mission, wide.Id, new EmployeeUpdateRequest { Title = "No" })).Status, "a mission token");
        }

        private static async Task ServerOwnedFieldsAsync(EmployeeFixture fx)
        {
            Employee claimed = new Employee("Claims", "employee.worker")
            {
                TenantId = EmployeeFixture.TenantB, IsBuiltIn = true, HasOffice = true, Exposure = EmployeeExposureEnum.Public,
                RuntimeKind = EmployeeRuntimeKindEnum.Remote, Status = EmployeeStatusEnum.Retired, CreatedByEmployeeId = "emp_x", CreatedByUserId = "usr_x"
            };
            Employee stored = (await fx.Employees.CreateAsync(fx.AdminA, claimed)).Employee!;
            AssertEqual(EmployeeFixture.TenantA, stored.TenantId);
            AssertFalse(stored.IsBuiltIn || stored.HasOffice, "flags");
            AssertEqual(EmployeeExposureEnum.None, stored.Exposure);
            AssertEqual(EmployeeRuntimeKindEnum.Local, stored.RuntimeKind);
            AssertEqual(EmployeeStatusEnum.Active, stored.Status);
            AssertNull(stored.CreatedByEmployeeId);
            AssertEqual(fx.AdminA.UserId, stored.CreatedByUserId);
            AssertEqual(fx.AdminA.UserId, stored.OwnerUserId, "a root answers to its creator");
            AssertEqual(DutyEnum.General, stored.Duties.Single(), "no duty named");

            Employee missingCaptain = new Employee("Missing Captain", "employee.worker") { CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = "cpt_none" } } };
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.CreateAsync(fx.AdminA, missingCaptain)).Status, "unknown captain");
            Employee nullMatcher = new Employee("Null Matcher", "employee.worker") { Ladder = new List<EmployeeCaptainPriority> { null! } };
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.CreateAsync(fx.AdminA, nullMatcher)).Status, "null rung");
            Employee foreignOwner = new Employee("Foreign Owner", "employee.worker") { OwnerUserId = fx.AdminB.UserId };
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.CreateAsync(fx.AdminA, foreignOwner)).Status, "owner of another tenant");
        }

        private static async Task CriteriaAndPagingAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            for (int i = 0; i < 5; i++) await fx.HireAsync(fx.AdminA, "Report " + i, root);
            await fx.Employees.UpdateAsync(fx.AdminA, root.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge, DutyEnum.Plan }, Shared = true });
            EnumerationQuery query = new EnumerationQuery { MaxResults = 2, Skip = 2, Order = EnumerationOrderEnum.CreatedAscending };
            EnumerationResult<Employee> page = await fx.Employees.EnumerateAsync(fx.AdminA, query, new EmployeeCriteria { ParentEmployeeId = root.Id });
            AssertEqual(5L, page.TotalRecords);
            AssertEqual("Report 2,Report 3", String.Join(",", page.Objects.Select(e => e.Name)));
            AssertEqual(DutyEnum.General, page.Objects[0].Duties.Single(), "child rows on a page");
            AssertEqual("Root", (await fx.Employees.EnumerateAsync(fx.AdminA, new EnumerationQuery(), new EmployeeCriteria { Duty = DutyEnum.Judge, Shared = true, IsBuiltIn = false, HasOffice = false, Status = EmployeeStatusEnum.Active })).Objects.Single().Name);
        }

        private static async Task MissionRecordsEmployeeAndRevisionAsync(EmployeeFixture fx)
        {
            Employee employee = await fx.HireAsync(fx.AdminA, "Runs Missions");
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission("m", "d") { TenantId = EmployeeFixture.TenantA, EmployeeId = employee.Id, RevisionId = employee.CurrentRevisionId });
            Mission read = (await fx.Db.Missions.ReadAsync(mission.Id))!;
            AssertEqual(employee.Id, read.EmployeeId);
            AssertEqual(employee.CurrentRevisionId, read.RevisionId);
            read.RevisionId = "erv_later";
            await fx.Db.Missions.UpdateAsync(read);
            AssertEqual("erv_later", (await fx.Db.Missions.ReadAsync(mission.Id))!.RevisionId);
            AssertNull((await fx.Db.Missions.ReadAsync((await fx.Db.Missions.CreateAsync(new Mission("n", "d"))).Id))!.EmployeeId, "unset");
        }

        private static async Task TenantPurgeRemovesEveryRowAsync(EmployeeFixture fx)
        {
            Employee a = await fx.HireAsync(fx.AdminA, "Purged");
            await fx.Employees.UpdateAsync(fx.AdminA, a.Id, new EmployeeUpdateRequest
            {
                CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "a" } },
                Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "b" } }
            });
            Employee b = await fx.HireAsync(fx.AdminB, "Kept");
            List<TenantPurgeTableCount> counts = await fx.Db.Tenants.PurgeRowsAsync(EmployeeFixture.TenantA);
            foreach (string table in new[] { "employees", "employee_duties", "employee_captain_priorities", "employee_ladder_rungs", "employee_revisions" })
                AssertTrue(counts.Any(c => c.Table == table && c.Rows > 0), table + " was purged");
            AssertNull(await fx.Db.Employees.ReadAsync(a.Id));
            AssertEqual(DutyEnum.General, (await fx.Db.Employees.ReadAsync(b.Id))!.Duties.Single());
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
