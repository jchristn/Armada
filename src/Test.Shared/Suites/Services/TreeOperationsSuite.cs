namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.3: moving, retiring and restoring employees, each with a preview that changes nothing.
    /// </summary>
    public sealed class TreeOperationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.TreeOperations";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("preview_changes_nothing", "A move preview names where it goes and who moves with it, and changes nothing", TestTags.Positive, PreviewChangesNothingAsync),
                Case("move_takes_the_subtree", "A move puts the employee and everyone below it under the new manager", TestTags.Positive, MoveTakesTheSubtreeAsync),
                Case("move_refusals", "A move below itself, under a retired manager, past the span limit or to the same place is refused with its code", TestTags.Negative, MoveRefusalsAsync),
                Case("agent_moves_within_its_team", "An agent moves employees only within its own team, never itself, and never to a root", TestTags.Negative, AgentMovesWithinItsTeamAsync),
                Case("move_revokes_authority_from_old_chain", "Authority a former manager passed down is revoked when the holder moves out from under it", TestTags.Positive, MoveRevokesAuthorityAsync),
                Case("retire_closes_inbox_and_revokes", "Retiring moves the reports, closes the open inbox items as Cancelled and revokes authority", TestTags.Positive, RetireClosesInboxAndRevokesAsync),
                Case("retire_preview_lists_open_work", "A retire preview lists the direct reports, the open inbox items and the authority that stops", TestTags.Positive, RetirePreviewListsOpenWorkAsync),
                Case("restore_is_a_persons_act", "Only a signed-in person restores, only a retired employee, and the employee comes back active", TestTags.Negative, RestoreIsAPersonsActAsync),
                Case("restore_counts_against_max_employees", "Restoring counts against the tenant's MaxEmployees like a hire", TestTags.Negative, RestoreCountsAgainstMaxEmployeesAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Tree operations (AG-3.3)", cases);
        }

        private static async Task PreviewChangesNothingAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            await fx.HireAsync(fx.AdminA, "Helper", worker);
            MovePreview preview = await tree.PreviewMoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = lead.Id });
            AssertEqual(0, preview.Refusals.Count, String.Join("; ", preview.Refusals.Select(r => r.Message)));
            AssertEqual(2, preview.Moving, "the employee and its report");
            AssertEqual("Lead", preview.ToManagerName);
            AssertNull((await fx.Db.Employees.ReadAsync(worker.Id))!.ParentEmployeeId, "nothing moved");
        }

        private static async Task MoveTakesTheSubtreeAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            Employee helper = await fx.HireAsync(fx.AdminA, "Helper", worker);
            List<EmployeeChange> changes = new List<EmployeeChange>();
            fx.Employees.OnEmployeeChanged = changes.Add;
            TreeOperationResult result = await tree.MoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = lead.Id, Reason = "Lead runs the build now." });
            AssertEqual(TreeOperationKindEnum.Move, result.Kind);
            AssertTrue(changes.Any(c => c.EmployeeId == worker.Id && c.Kind == EmployeeChangeKindEnum.Moved), "employee.changed reports the move as Moved");
            AssertEqual(lead.Id, result.Employee!.ParentEmployeeId);
            AssertEqual(worker.Id, (await fx.Db.Employees.ReadAsync(helper.Id))!.ParentEmployeeId, "the report stays with its manager");
            List<Employee> chain = await fx.Db.Employees.EnumerateChainAsync(EmployeeFixture.TenantA, helper.Id);
            AssertTrue(chain.Any(e => e.Id == lead.Id), "the report is below the new manager");
            AssertNull(result.Employee.OwnerUserId, "an employee with a manager answers to it");
        }

        private static async Task MoveRefusalsAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees, new ArmadaSettings { Guards = new GuardSettings { Span = new GuardLimitSettings(1) } });
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Employee helper = await fx.HireAsync(fx.AdminA, "Helper", worker);
            Employee other = await fx.HireAsync(fx.AdminA, "Other");
            Employee gone = await fx.HireAsync(fx.AdminA, "Gone");
            await tree.RetireAsync(fx.AdminA, gone.Id, null);

            await AssertRefusedAsync(() => tree.MoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = helper.Id }), "Cycle");
            await AssertRefusedAsync(() => tree.MoveAsync(fx.AdminA, other.Id, new MoveRequest { ManagerId = gone.Id }), "ManagerRetired");
            await AssertRefusedAsync(() => tree.MoveAsync(fx.AdminA, other.Id, new MoveRequest { ManagerId = lead.Id }), "TooManyReports");
            await AssertRefusedAsync(() => tree.MoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = lead.Id }), "InvalidRequest");
            AssertEqual(lead.Id, (await fx.Db.Employees.ReadAsync(worker.Id))!.ParentEmployeeId, "a refused move changes nothing");

            // The TreeDepth guard a hire checks: the deepest employee that moves (Helper) would stand two levels down.
            TreeOperationService shallow = new TreeOperationService(fx.Db, fx.Employees, new ArmadaSettings { Guards = new GuardSettings { TreeDepth = new GuardLimitSettings(1) } });
            await AssertRefusedAsync(() => shallow.MoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = other.Id }), "TooDeep");
            AssertEqual(0, (await shallow.PreviewMoveAsync(fx.AdminA, helper.Id, new MoveRequest { ManagerId = other.Id })).Refusals.Count, "one level down is inside the limit");
        }

        private static async Task AgentMovesWithinItsTeamAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee left = await fx.HireAsync(fx.AdminA, "Left", lead);
            Employee right = await fx.HireAsync(fx.AdminA, "Right", lead);
            Employee outsider = await fx.HireAsync(fx.AdminA, "Outsider");
            AuthContext agent = AgentOf(fx, lead);

            TreeOperationResult moved = await tree.MoveAsync(agent, right.Id, new MoveRequest { ManagerId = left.Id });
            AssertEqual(left.Id, moved.Employee!.ParentEmployeeId, "within its team");
            await AssertRefusedAsync(() => tree.MoveAsync(agent, outsider.Id, new MoveRequest { ManagerId = left.Id }), "Forbidden");
            await AssertRefusedAsync(() => tree.MoveAsync(agent, right.Id, new MoveRequest { ManagerId = outsider.Id }), "Forbidden");
            await AssertRefusedAsync(() => tree.MoveAsync(agent, lead.Id, new MoveRequest { ManagerId = outsider.Id }), "Forbidden");
            await AssertRefusedAsync(() => tree.MoveAsync(agent, right.Id, new MoveRequest()), "PersonOnly");
        }

        private static async Task MoveRevokesAuthorityAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee other = await fx.HireAsync(fx.AdminA, "Other Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            AuthorityItem passed = await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByEmployeeId = lead.Id,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) }
            });
            AuthorityItem fromPerson = await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = fx.AdminA.UserId,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) }
            });

            MovePreview preview = await tree.PreviewMoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = other.Id });
            AssertEqual(passed.Id, preview.AuthorityLost.Single().ItemId, "the preview names the item that stops");
            TreeOperationResult result = await tree.MoveAsync(fx.AdminA, worker.Id, new MoveRequest { ManagerId = other.Id });
            AssertEqual(passed.Id, result.AuthorityRevoked.Single().ItemId);
            AssertNotNull((await fx.Db.AuthorityItems.ReadAsync(EmployeeFixture.TenantA, passed.Id))!.RevokedUtc, "revoked");
            AssertNull((await fx.Db.AuthorityItems.ReadAsync(EmployeeFixture.TenantA, fromPerson.Id))!.RevokedUtc, "a person's grant stays");
        }

        private static async Task RetireClosesInboxAndRevokesAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Employee helper = await fx.HireAsync(fx.AdminA, "Helper", worker);
            AuthorityItem item = await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = fx.AdminA.UserId,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) }
            });
            EmployeeInboxItem message = new EmployeeInboxItem { TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id, SenderUserId = fx.AdminA.UserId, Body = "Please look." };
            AssertTrue(await fx.Db.EmployeeInbox.TryCreateAsync(message), "inbox item stored");

            TreeOperationResult result = await tree.RetireAsync(fx.AdminA, worker.Id, new RetireRequest { Reason = "Merged into Lead." });
            AssertEqual(EmployeeStatusEnum.Retired, result.Employee!.Status);
            AssertEqual(helper.Id, result.ReportsMoved.Single());
            AssertEqual(lead.Id, (await fx.Db.Employees.ReadAsync(helper.Id))!.ParentEmployeeId, "the report moved to the manager");
            AssertEqual(1, result.InboxItemsClosed);
            EmployeeInboxItem closed = (await fx.Db.EmployeeInbox.ReadAsync(message.Id))!;
            AssertEqual(InboxItemOutcomeEnum.Cancelled, closed.Outcome, "the sender sees it was not answered");
            AssertEqual(item.Id, result.AuthorityRevoked.Single().ItemId);
            AssertNotNull((await fx.Db.AuthorityItems.ReadAsync(EmployeeFixture.TenantA, item.Id))!.RevokedUtc);
        }

        private static async Task RetirePreviewListsOpenWorkAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            await fx.HireAsync(fx.AdminA, "Helper", worker);
            AssertTrue(await fx.Db.EmployeeInbox.TryCreateAsync(new EmployeeInboxItem { TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id, Body = "Open." }), "stored");
            StandingOrder order = new StandingOrder { TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id };
            await fx.Db.StandingOrders.CreateAsync(order, new StandingOrderRevision { StandingOrderId = order.Id, TenantId = order.TenantId });
            RetirePreview preview = await tree.PreviewRetireAsync(fx.AdminA, worker.Id, null);
            AssertEqual(order.Id, preview.StandingOrders.Single(), "its standing order is listed");
            AssertEqual(0, preview.Refusals.Count, String.Join("; ", preview.Refusals.Select(r => r.Message)));
            AssertEqual("Lead", preview.SuccessorName, "the manager by default");
            AssertEqual("Helper", preview.DirectReports.Single().Name);
            AssertTrue(preview.OpenWork.Any(w => w.Kind == "inbox"), "the open inbox item is listed");
            AssertEqual(EmployeeStatusEnum.Active, (await fx.Db.Employees.ReadAsync(worker.Id))!.Status, "nothing changed");
        }

        private static async Task RestoreIsAPersonsActAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            AuthContext person = PersonOf(fx.AdminA);
            await AssertRefusedAsync(() => tree.RestoreAsync(person, worker.Id, null), "NotRetired");
            await tree.RetireAsync(fx.AdminA, worker.Id, null);
            await AssertThrowsAsync<PersonOnlyException>(() => tree.RestoreAsync(fx.AdminA, worker.Id, null), "a token is not a person");
            await AssertThrowsAsync<PersonOnlyException>(() => tree.RestoreAsync(AgentOf(fx, lead), worker.Id, null), "an agent is not a person");
            TreeOperationResult restored = await tree.RestoreAsync(person, worker.Id, new RestoreRequest { Reason = "Needed again." });
            AssertEqual(EmployeeStatusEnum.Active, restored.Employee!.Status);
            AssertEqual(lead.Id, restored.Employee.ParentEmployeeId, "back under its old manager");
        }

        private static async Task RestoreCountsAgainstMaxEmployeesAsync(EmployeeFixture fx)
        {
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            await tree.RetireAsync(fx.AdminA, worker.Id, null);
            await fx.HireAsync(fx.AdminA, "Worker B");
            await fx.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = EmployeeFixture.TenantA, MaxEmployees = 1 });
            await AssertThrowsAsync<TenantLimitExceededException>(() => tree.RestoreAsync(PersonOf(fx.AdminA), worker.Id, null), "the limit holds");
            AssertEqual(EmployeeStatusEnum.Retired, (await fx.Db.Employees.ReadAsync(worker.Id))!.Status);
        }

        private static AuthContext AgentOf(EmployeeFixture fx, Employee employee)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, IsTenantAdmin = true, EmployeeId = employee.Id, RunTokenId = "rtk_test" };
        }

        private static AuthContext PersonOf(AuthContext caller)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = caller.TenantId, UserId = caller.UserId, IsTenantAdmin = caller.IsTenantAdmin, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(10) };
        }

        private static async Task AssertRefusedAsync(Func<Task> act, string code)
        {
            try
            {
                await act();
            }
            catch (OrganizationRefusedException ex)
            {
                AssertEqual(code, ex.Code, ex.Message);
                return;
            }
            catch (Exception ex) when ((code == "Forbidden" && ex is UnauthorizedAccessException) || (code == "InvalidRequest" && ex is ArgumentException))
            {
                return;
            }

            throw new AssertionException("expected the refusal " + code);
        }

        private static async Task AssertThrowsAsync<T>(Func<Task> act, string message) where T : Exception
        {
            try
            {
                await act();
            }
            catch (T)
            {
                return;
            }

            throw new AssertionException("expected " + typeof(T).Name + ": " + message);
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
