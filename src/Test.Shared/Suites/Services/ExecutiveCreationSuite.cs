namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Creating an executive: the starting points, the preview before and after, who may do it, and all or nothing (AG-2.16).
    /// </summary>
    public sealed class ExecutiveCreationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ExecutiveCreation";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Pure("points_build_on_each_other", "Each starting point stands for the authority it names, inside the reach and the captains", TestTags.Positive, Points),
                Pure("requests_that_cannot_be_written_out", "A missing reach, a choice that does not belong and captains that fit no scope are refused", TestTags.Negative, BadRequests),
                Pure("gate_sees_authority", "Only a request that gives no authority passes as plain creation", TestTags.Negative, Gate),
                Case("blank_gets_nothing", "With nothing ticked the executive has an office, the caller as owner and no authority", TestTags.Positive, BlankAsync),
                Case("preview_matches_what_is_created", "The preview before creation says what the preview after it says", TestTags.Positive, PreviewAsync),
                Case("captains_can_anyway", "With a captain that runs every command, landing is not said to wait for approval", TestTags.Negative, BypassAsync),
                Case("only_a_person", "A token creates no executive, and authority takes an elevation from every client", TestTags.Negative, OnlyPersonAsync),
                Case("no_more_than_the_caller", "A person grants nothing they could not do, names no other owner without being an admin, and leaves nothing behind", TestTags.Negative, CallerLimitsAsync),
                Case("all_or_nothing", "When the authority cannot be stored there is no executive either", TestTags.Negative, AtomicAsync),
                Case("limits", "The plan's executive limit refuses with its code", TestTags.Negative, LimitsAsync),
                Case("owner_is_a_persons_act", "A token moves no executive to another owner or manager through the employee service", TestTags.Negative, OwnerAsync),
                Case("template_orders", "Every template brings an order that can run; it waits as a draft, or starts with the person's changes at hiring", TestTags.Positive, TemplateOrdersAsync),
                Case("bad_order_creates_nobody", "An order that cannot run, or starting one that is not there, is refused before anything is written", TestTags.Negative, BadOrderAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Creating an executive (AG-2.16)", cases);
        }

        private static void Points()
        {
            AssertEqual("", Kinds(new ExecutiveCreateRequest()), "nothing ticked");
            AssertEqual("", Kinds(Request(ExecutiveStartingPointEnum.AskFirst)));
            AssertEqual("Dispatch,ChoosePipeline,ChooseCaptain", Kinds(Request(ExecutiveStartingPointEnum.Dispatch)));
            AssertEqual("Dispatch,ChoosePipeline,ChooseCaptain,Hire,Retune,Retire", Kinds(Request(ExecutiveStartingPointEnum.RunATeam)));
            AssertEqual("Dispatch,ChoosePipeline,ChooseCaptain,Hire,Retune,Retire,OpenPullRequest", Kinds(Request(ExecutiveStartingPointEnum.Ship)));
            ExecutiveCreateRequest request = Request(ExecutiveStartingPointEnum.Ship);
            request.ShipBy = AuthorityKindEnum.Land;
            request.HeadcountLimit = 3;
            request.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
            List<AuthorityGrantRequest> items = ExecutiveStartingPoints.Expand(request);
            AssertEqual("vsl_1", items.Single(i => i.Kind == AuthorityKindEnum.Land).Scopes.Single().Value, "lands on the vessel named");
            AssertEqual(3, items.Single(i => i.Kind == AuthorityKindEnum.Hire).HeadcountLimit);
            AuthorityScope captains = items.Single(i => i.Kind == AuthorityKindEnum.ChooseCaptain).Scopes.Single();
            AssertEqual("Runtime Codex", captains.Kind + " " + captains.Value, "chooses among its own captains");
            AssertEqual(0, request.Authority.Count, "the request stays as it was");
        }

        private static void BadRequests()
        {
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(new ExecutiveCreateRequest { StartingPoint = ExecutiveStartingPointEnum.Dispatch }), "no reach");
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(new ExecutiveCreateRequest { ShipBy = AuthorityKindEnum.Land }), "ShipBy without Ship");
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(new ExecutiveCreateRequest { HeadcountLimit = 2 }), "a headcount without hiring");
            ExecutiveCreateRequest odd = Request(ExecutiveStartingPointEnum.Ship);
            odd.ShipBy = AuthorityKindEnum.Hire;
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(odd), "ships by hiring");
            ExecutiveCreateRequest model = Request(ExecutiveStartingPointEnum.Dispatch);
            model.CaptainPriorities.Add(new EmployeeCaptainPriority { Model = "opus" });
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(model), "a matcher no scope stands for");
            ExecutiveCreateRequest reach = new ExecutiveCreateRequest();
            reach.Reach.Add(new AuthorityScope(AuthorityScopeKindEnum.Captain, "*"));
            AssertThrows<ArgumentException>(() => ExecutiveStartingPoints.Expand(reach), "a captain is no place");
        }

        private static void Gate()
        {
            AssertEqual("CreateExecutive", Act("POST", "/api/v1/executives", "{\"Name\":\"x\"}"));
            AssertEqual("CreateExecutive", Act("POST", "/api/v1/executives", "{\"StartingPoint\":\"AskFirst\",\"Authority\":[]}"));
            foreach (string body in new[] { "{\"StartingPoint\":\"Ship\"}", "{\"startingPoint\":3}", "{\"Authority\":[{\"Kind\":\"Hire\"}]}", "{\"Authority\":7}", "not json" })
                AssertEqual("GrantAuthority", Act("POST", "/api/v1/executives", body), body);
            AssertEqual("ChangeOwner", Act("PUT", "/api/v1/employees/{id}", "{\"OwnerUserId\":\"usr_1\"}"));
            AssertEqual("ChangeOwner", Act("PUT", "/api/v1/executives/{id}", "{\"parentEmployeeId\":null}"));
            AssertEqual("", Act("PUT", "/api/v1/employees/{id}", "{\"Title\":\"x\",\"ParentEmployeeId\":\"emp_1\"}"), "moving a plain employee");
            AssertEqual("", Act("PUT", "/api/v1/executives/{id}", "{\"Title\":\"x\"}"));
            AssertEqual("ChangeOwner", AuthorityAct.ForTool("update_employee", "{\"employeeId\":\"emp_1\",\"ownerUserId\":\"usr_1\"}").PersonOnly?.Name);

            string Act(string method, string route, string body)
            {
                return AuthorityAct.ForRoute(method, route, body).PersonOnly?.Name ?? "";
            }
        }

        private static async Task BlankAsync(AuthorityFixture fx)
        {
            EmployeeWriteResult result = await Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = " Nora ", Reason = "first" });
            Employee made = result.Employee ?? throw new AssertionException(result.Message ?? "refused");
            AssertTrue(made.HasOffice && !made.IsBuiltIn, "an executive");
            AssertEqual("Nora executive.system " + fx.Admin.UserId, made.Name + " " + made.PromptTemplateName + " " + made.OwnerUserId);
            AssertNull(made.ParentEmployeeId);
            AssertEqual(0L, (await fx.Grants.EnumerateAsync(fx.Admin, made.Id, new EnumerationQuery()))!.TotalRecords, "no authority");

            Employee product = (await Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "Paula", Template = "vpofproduct" })).Employee!;
            AssertEqual("VP of Product " + ExecutiveTemplateCatalog.VpOfProductPrompt, product.Title + " " + product.PromptTemplateName, "the template fills what is empty");
            await AssertThrowsAsync<ArgumentException>(() => Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "x", Template = "Cto" }), "no such template");
            await AssertThrowsAsync<ArgumentException>(() => Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest()), "no name");
        }

        private static async Task PreviewAsync(AuthorityFixture fx)
        {
            ExecutiveCreateRequest request = Request(ExecutiveStartingPointEnum.Ship, fx.Vessel1.Id);
            request.Name = "Vera";
            int before = (await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Count;
            ExecutivePreview preview = (await Service(fx).PreviewAsync(fx.Admin, request)).Value!;
            AssertEqual(before, (await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Count, "a preview writes nothing");
            AssertEqual(7, preview.Authority.Count);
            AssertEqual("Dispatch,ChoosePipeline,ChooseCaptain,Hire,Retune,Retire,OpenPullRequest", String.Join(",", preview.Lines.Where(l => l.WithoutAsking).Select(l => l.Kind).OrderBy(k => ExecutiveStartingPoints.Expand(request).FindIndex(i => i.Kind == k))));
            AuthorityPreviewLimit place = preview.Lines.Single(l => l.Kind == AuthorityKindEnum.Dispatch).Grants.Single().Limits.Single();
            AssertEqual(ServerMessages.AuthorityPlaces, place.TextKey);
            AssertContains(fx.Vessel1.Name, place.Text);
            AssertTrue(preview.NotCovered.Contains(ServerMessages.AuthorityNotBypass), "what authority does not cover");
            AssertTrue(preview.Lines.Single(l => l.Kind == AuthorityKindEnum.PostOutward).CanBeGranted, "outside the starting point, and a person can grant it");

            Employee made = (await Service(fx).CreateAsync(fx.Admin, request)).Employee!;
            AuthorityPreview after = (await fx.Grants.PreviewAsync(fx.Admin, made.Id, null)).Value!;
            AssertEqual(String.Join("\n", preview.Lines.Select(l => l.Text)), String.Join("\n", after.Lines.Select(l => l.Text)), "the same words before and after");
            AssertTrue((await fx.Grants.EnumerateAsync(fx.Admin, made.Id, new EnumerationQuery()))!.Objects.All(i => i.GrantedByUserId == fx.Admin.UserId), "granted by the person");
        }

        private static async Task BypassAsync(AuthorityFixture fx)
        {
            ContainmentService containment = new ContainmentService(fx.Db, new ArmadaSettings(), () => new List<ContainmentHarbor>());
            fx.Grants.Containment = containment;
            AuthorityPreviewLine careful = await LandAsync();
            AssertFalse(careful.CaptainsCanAnyway, "no captain runs everything");
            Captain captain = new Captain("free", AgentRuntimeEnum.ClaudeCode) { TenantId = EmployeeFixture.TenantA, CliPermissionPolicy = CliPermissionPolicyEnum.Bypass };
            await fx.Db.Captains.CreateAsync(captain);
            AuthorityPreviewLine free = await LandAsync();
            AssertTrue(free.CaptainsCanAnyway && !free.WithoutAsking, "said as it is");
            AssertContains("anyway", free.Text);
            AssertFalse(free.Text.Contains("asks each time", StringComparison.Ordinal), "never that it would ask");

            async Task<AuthorityPreviewLine> LandAsync()
            {
                ExecutivePreview preview = (await Service(fx).PreviewAsync(fx.Admin, new ExecutiveCreateRequest())).Value!;
                AssertNotNull(preview.Containment, "the containment statement");
                return preview.Lines.Single(l => l.Kind == AuthorityKindEnum.Land);
            }
        }

        private static async Task OnlyPersonAsync(AuthorityFixture fx)
        {
            ExecutiveCreateRequest plain = new ExecutiveCreateRequest { Name = "Token made" };
            AssertEqual(ActRefusal.PersonOnly, (await RefusedAsync(() => Service(fx).CreateAsync(fx.AsToken(fx.Admin), plain))).Code);
            AssertEqual(ActRefusal.PersonOnly, (await RefusedAsync(() => Service(fx).CreateAsync(fx.RunOf(fx.Vp), plain))).Code);
            AuthContext stale = AuthorityFixture.AsPerson(fx.Admin);
            stale.ElevatedUntilUtc = null;
            stale.CredentialClient = CredentialClientEnum.Dashboard;
            ExecutiveCreateRequest strong = Request(ExecutiveStartingPointEnum.Dispatch, fx.Vessel1.Id);
            strong.Name = "Strong";
            AssertEqual(ActRefusal.ElevationRequired, (await RefusedAsync(() => Service(fx).CreateAsync(stale, strong))).Code);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await Service(fx).CreateAsync(stale, plain)).Status, "without authority the dashboard needs no password");
        }

        private static async Task CallerLimitsAsync(AuthorityFixture fx)
        {
            AuthContext user = AuthorityFixture.AsPerson(fx.Employees.UserA);
            ExecutiveCreateRequest request = Request(ExecutiveStartingPointEnum.Ship, fx.Vessel1.Id);
            request.Name = "Too strong";
            request.ShipBy = AuthorityKindEnum.Land;
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await Service(fx).PreviewAsync(user, request)).Status, "the preview says so first");
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await Service(fx).CreateAsync(user, request)).Status);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await Service(fx).CreateAsync(user, new ExecutiveCreateRequest { Name = "Too strong", OwnerUserId = fx.Admin.UserId })).Status, "somebody else's");
            AssertFalse((await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Any(e => e.Name == "Too strong"), "nothing is left");
        }

        private static async Task AtomicAsync(AuthorityFixture fx)
        {
            Employee employee = new Employee("Half made", "executive.system") { TenantId = EmployeeFixture.TenantA, OwnerUserId = fx.Admin.UserId, HasOffice = true };
            AuthorityItem item = new AuthorityItem { TenantId = EmployeeFixture.TenantA, EmployeeId = employee.Id, Kind = AuthorityKindEnum.Retire, GrantedByUserId = fx.Admin.UserId };
            bool failed = false;
            try { await fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Person), new List<AuthorityItem> { item, item }, null); }
            catch (Exception) { failed = true; }
            AssertTrue(failed, "one id twice");
            AssertNull(await fx.Db.Employees.ReadAsync(EmployeeFixture.TenantA, employee.Id), "no executive");
            item.EmployeeId = fx.Vp.Id;
            await AssertThrowsAsync<ArgumentException>(() => fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Person), new List<AuthorityItem> { item }, null), "another employee's");
        }

        private static async Task LimitsAsync(AuthorityFixture fx)
        {
            await fx.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = EmployeeFixture.TenantA, MaxExecutives = 1 });
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "One" })).Status);
            await AssertThrowsAsync<TenantLimitExceededException>(() => Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "Two" }), "over the plan");
        }

        private static async Task OwnerAsync(AuthorityFixture fx)
        {
            Employee made = (await Service(fx).CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "Moved" })).Employee!;
            EmployeeService employees = fx.Employees.Employees;
            EmployeeUpdateRequest owner = new EmployeeUpdateRequest { OwnerUserId = fx.Grantor.UserId };
            EmployeeUpdateRequest manager = new EmployeeUpdateRequest { ParentEmployeeId = fx.Vp.Id };
            foreach (EmployeeUpdateRequest update in new[] { owner, manager }) await RefusedAsync(() => employees.UpdateAsync(fx.AsToken(fx.Admin), made.Id, update));
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await employees.UpdateAsync(fx.AsToken(fx.Admin), made.Id, new EmployeeUpdateRequest { Title = "Chief" })).Status, "a token changes its title");
            AssertEqual(fx.Grantor.UserId, (await employees.UpdateAsync(fx.Admin, made.Id, owner)).Employee?.OwnerUserId, "the person does");
        }

        private static async Task TemplateOrdersAsync(AuthorityFixture fx)
        {
            WakeRig rig = new WakeRig(fx);
            ExecutiveCreationService service = Service(fx);
            service.Orders = rig.Orders;
            foreach (ExecutiveTemplate template in ExecutiveTemplateCatalog.All())
            {
                Employee made = (await service.CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = template.Id, Template = template.Id })).Employee!;
                StandingOrder draft = (await rig.Orders.EnumerateAsync(fx.Admin, new EnumerationQuery(), new StandingOrderCriteria { EmployeeId = made.Id })).Objects.Single();
                AssertEqual(StandingOrderStateEnum.Draft, draft.State, template.Id);
                AssertEqual(template.StandingOrder.Title, draft.Definition.Title);
                AssertTrue(template.StandingOrder.Objective.Length > 0 && template.StandingOrder.Healthy != null && template.StandingOrder.MayDo != null, template.Id + " says what to do");
                NextWake idle = await rig.Orders.ReadNextWakeAsync(fx.Admin, made.Id);
                AssertTrue(idle.DueUtc == null && idle.Triggers == 0 && idle.Drafts == 1, "nothing wakes it yet, and a draft waits");
                AssertNotNull((await rig.Orders.ResumeAsync(fx.Admin, draft.Id, null)).NextDueUtc, template.Id + " can run");
            }

            Employee started = (await service.CreateAsync(fx.Admin, new ExecutiveCreateRequest
            {
                Name = "Cleo", Template = "ChiefOfStaff", StartStandingOrder = true, StandingOrder = new StandingOrderRequest { CronExpression = "30 7 * * *", TimeZone = "Europe/Rome" }
            })).Employee!;
            StandingOrder order = (await rig.Orders.EnumerateAsync(fx.Admin, new EnumerationQuery(), new StandingOrderCriteria { EmployeeId = started.Id })).Objects.Single();
            AssertEqual("Active 30 7 * * * Europe/Rome Morning brief", order.State + " " + order.Definition.CronExpression + " " + order.Definition.TimeZone + " " + order.Definition.Title);
            AssertEqual(fx.Admin.UserId, order.RequestedByUserId);
            NextWake next = await rig.Orders.ReadNextWakeAsync(fx.Admin, "Cleo");
            AssertEqual(order.NextDueUtc, next.DueUtc);
            AssertEqual("Morning brief", next.Title);

            OrganizationTreeNode node = new OrganizationTreeNode(started);
            await new OrganizationHealth(fx.Db).StampAsync(new List<OrganizationTreeNode> { node }, DateTime.UtcNow);
            AssertEqual(next.DueUtc, node.NextWake?.DueUtc, "the tree says the same");
            Employee blank = (await service.CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "Blank" })).Employee!;
            AssertEqual(0, (await rig.Orders.ReadNextWakeAsync(fx.Admin, blank.Id)).Drafts, "a blank one brings none");
        }

        private static async Task BadOrderAsync(AuthorityFixture fx)
        {
            ExecutiveCreationService service = Service(fx);
            service.Orders = new WakeRig(fx).Orders;
            ExecutiveCreateRequest often = new ExecutiveCreateRequest { Name = "Often", Template = "Watcher", StandingOrder = new StandingOrderRequest { MinIntervalMinutes = 1 } };
            await AssertThrowsAsync<StandingOrderRefusedException>(() => service.CreateAsync(fx.Admin, often));
            await AssertThrowsAsync<StandingOrderRefusedException>(() => service.PreviewAsync(fx.Admin, often), "the preview says so too");
            await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(fx.Admin, new ExecutiveCreateRequest { Name = "Often", StartStandingOrder = true }), "nothing to start");
            AssertNull(await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Often"), "nobody was created");
        }

        private static ExecutiveCreationService Service(AuthorityFixture fx)
        {
            return new ExecutiveCreationService(fx.Db, fx.Employees.Employees, fx.Grants, new ArmadaSettings());
        }

        private static ExecutiveCreateRequest Request(ExecutiveStartingPointEnum point, string vesselId = "vsl_1")
        {
            return new ExecutiveCreateRequest { StartingPoint = point, Reach = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, vesselId) } };
        }

        private static string Kinds(ExecutiveCreateRequest request)
        {
            return String.Join(",", ExecutiveStartingPoints.Expand(request).Select(i => i.Kind));
        }

        private static async Task<PersonOnlyException> RefusedAsync(Func<Task> act)
        {
            try { await act().ConfigureAwait(false); }
            catch (PersonOnlyException refused) { return refused; }
            throw new AssertionException("expected a refusal");
        }

        private static TestCaseDescriptor Pure(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fixture = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                foreach (string template in ExecutiveTemplateCatalog.All().Select(t => t.PromptTemplateName).Append("executive.system"))
                    await fixture.Db.PromptTemplates.CreateAsync(new PromptTemplate(template, "Talk to people.") { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
                await body(fixture).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
