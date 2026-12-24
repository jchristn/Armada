namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.2 to AG-2.4: random runs, conversations and tokens call random tools with random arguments through the gate in front
    /// of the MCP tools, while grants come and go. A second, simpler reading of the rules says which calls may run. The seed is
    /// fixed and printed, and the time is bounded.
    /// </summary>
    public sealed class AuthorityFuzzSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.AuthorityFuzz";
        private static readonly int _Seed = Int32.TryParse(Environment.GetEnvironmentVariable("ARMADA_FUZZ_SEED"), out int chosen) ? chosen : 20002;
        private static readonly int _Calls = Int32.TryParse(Environment.GetEnvironmentVariable("ARMADA_FUZZ_CALLS"), out int wanted) ? wanted : 2500;
        private static readonly TimeSpan _Budget = TimeSpan.FromSeconds(Int32.TryParse(Environment.GetEnvironmentVariable("ARMADA_FUZZ_SECONDS"), out int seconds) && seconds > 0 ? seconds : 60);
        private static readonly string[] _Dispatching = { "dispatch", "create_mission" };
        private static readonly string[] _Changing = { "update_employee", "retire_employee", "rollback_employee" };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Authority fuzz (AG-2.2 to AG-2.4)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "random_calls", "No random caller gets an act past the gate that a second reading of the rules refuses", async ct => await RandomCallsAsync(), tags: new List<string> { TestTags.Negative, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "random_freezes", "Random people, tokens and runs freeze and release random scopes, and only the callers a second reading of the freeze rules allows get through", async ct => await RandomFreezesAsync(), tags: new List<string> { TestTags.Negative, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "random_proposals", "An act outside the authority waits and runs only for an approver whose role covers it, whoever else answers first", async ct => await RandomProposalsAsync(), tags: new List<string> { TestTags.Negative, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "every_route", "Every REST route refuses every kind of principal that has no right to it", async ct => await AuthorityFuzzLive.EveryRouteAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "every_command", "Every WebSocket command refuses every kind of principal that has no right to it", async ct => await AuthorityFuzzLive.EveryCommandAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "every_tool", "Every MCP tool refuses every kind of principal that has no right to it", async ct => await AuthorityFuzzLive.EveryToolAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "foreign_tenant", "The tenant admin of another tenant reaches no record of the first tenant through any route, command or tool", async ct => await AuthorityFuzzForeign.EverySurfaceAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "coverage_check_catches_a_skip", "The check that ends every sweep fails when one entry or one principal was skipped", async ct => await CoverageCheckAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "undeclared_arguments", "A run that names its own vessel or report to a tool that takes no such argument is refused", async ct => await AuthorityFuzzLive.UndeclaredArgumentsAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "hostile_captain_shared_account", "A hostile captain under the Admiral's own account gets nothing through the API, and what it gets around it is what the level says", async ct => await HostileCaptainRun.SharedAccountAsync(), tags: new List<string> { TestTags.Negative })
            });
        }

        // AG-2.20: a person freezes what is under an office they belong to and releases what its approver set may; a run freezes
        // below itself and never releases; a freeze a guard placed takes a signed-in person.
        private static async Task RandomFreezesAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            Random random = new Random(_Seed + 2);
            LoggingModule quiet = LocalLogging.Create();
            LineageContext lineages = new LineageContext(fx.Db, new ArmadaSettings(), quiet);
            FreezeService freezes = new FreezeService(fx.Db, quiet, lineages);
            const string owner = "usr_fz_owner", member = "usr_fz_member", approver = "usr_fz_approver", nobody = "usr_fz_nobody", direct = "usr_fz_direct";
            foreach (string id in new[] { owner, member, approver, nobody, direct })
                await fx.Db.Users.CreateAsync(new UserMaster(EmployeeFixture.TenantA, id + "@example.com", "password") { Id = id });
            fx.Vp.OwnerUserId = owner;
            fx.Vp.HasOffice = true;
            await fx.Db.Employees.UpdateAsync(fx.Vp, null, null);
            await fx.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Vp.Id, UserId = member, CanApprove = false });
            await fx.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Vp.Id, UserId = approver, CanApprove = true });

            Employee[] employees = { fx.Vp, fx.Director, fx.Builder, fx.Other };
            Dictionary<string, Employee?> managers = new Dictionary<string, Employee?> { { fx.Vp.Id, null }, { fx.Director.Id, fx.Vp }, { fx.Builder.Id, fx.Director }, { fx.Other.Id, null } };
            List<Lineage> opened = new List<Lineage>();
            foreach (Employee? root in new Employee?[] { fx.Director, fx.Other, null })
            {
                LineageOpening opening = new LineageOpening { TenantId = EmployeeFixture.TenantA, RootKind = root == null ? LineageRootKindEnum.Person : LineageRootKindEnum.Schedule, RootEmployeeId = root?.Id };
                opening.UserIds.Add(root == null ? direct : fx.Admin.UserId!);
                opened.Add(await lineages.OpenAsync(opening));
            }

            List<FuzzCaller> callers = new List<FuzzCaller>();
            foreach (string id in new[] { owner, member, approver, nobody, direct }) callers.Add(new FuzzCaller(id, AuthorityFixture.AsPerson(AuthContext.Authenticated(EmployeeFixture.TenantA, id, false, false, "Session"))));
            callers.Add(new FuzzCaller("tenant admin", fx.Grantor));
            callers.Add(new FuzzCaller("global admin", AuthorityFixture.AsPerson(AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_fz_global", true, false, "Session"))));
            callers.Add(new FuzzCaller("admin of B", AuthorityFixture.AsPerson(fx.Employees.AdminB)));
            callers.Add(new FuzzCaller("approver's token", fx.AsToken(AuthContext.Authenticated(EmployeeFixture.TenantA, approver, false, false, "Bearer"))));
            callers.Add(new FuzzCaller("tenant admin's token", fx.AsToken(fx.Grantor)));
            foreach (Employee employee in employees) callers.Add(new FuzzCaller("run of " + employee.Name, fx.RunOf(employee), employee));

            int placed = 0, released = 0, refused = 0, guards = 0;
            Stopwatch clock = Stopwatch.StartNew();
            for (int call = 0; call < _Calls / 5 && clock.Elapsed < _Budget; call++)
            {
                FuzzCaller caller = callers[random.Next(callers.Count)];
                List<Freeze> active = await fx.Db.Freezes.EnumerateActiveAsync(null);
                if (call % 15 == 0 || active.Count == 0 || random.Next(2) == 0)
                {
                    if (call % 15 == 0)
                    {
                        Lineage tripped = opened[random.Next(opened.Count)];
                        await lineages.Freezes.PlaceAsync(new Freeze { TenantId = EmployeeFixture.TenantA, Scope = FreezeScopeEnum.Lineage, ScopeId = tripped.Id, Reason = "limit", PlacedBy = FreezePlacerEnum.Guard, Guard = GuardEnum.LineageWork });
                        guards++;
                        continue;
                    }

                    FreezeScopeEnum scope = Enum.GetValues<FreezeScopeEnum>()[random.Next(5)];
                    Employee? target = scope == FreezeScopeEnum.Employee || scope == FreezeScopeEnum.Subtree ? employees[random.Next(employees.Length)] : null;
                    Lineage? line = scope == FreezeScopeEnum.Lineage ? opened[random.Next(opened.Count)] : null;
                    FreezeRequest request = new FreezeRequest { Scope = scope, ScopeId = target?.Id ?? line?.Id, Reason = "fuzz", Cancel = random.Next(2) == 0 };
                    bool expected = MayPlace(caller, scope, target ?? (line?.RootEmployeeId == null ? null : employees.Single(e => e.Id == line.RootEmployeeId)), line);
                    string context = "seed " + (_Seed + 2) + " call " + call + ": " + caller.Label + " freezes " + scope + " " + (target?.Name ?? line?.Id ?? "");
                    Exception? error = await TryAsync(() => freezes.PlaceAsync(caller.Context, request, "fuzz"));
                    if (expected) AssertNull(error, context + " " + error?.Message);
                    else AssertTrue(error is KeyNotFoundException || error?.GetType() == typeof(UnauthorizedAccessException), context + " was " + (error?.GetType().Name ?? "allowed"));
                    if (error == null) placed++;
                    else refused++;
                }
                else
                {
                    Freeze freeze = active[random.Next(active.Count)];
                    Lineage? line = freeze.Scope == FreezeScopeEnum.Lineage ? opened.Single(l => l.Id == freeze.ScopeId) : null;
                    Employee? target = freeze.Scope == FreezeScopeEnum.Employee || freeze.Scope == FreezeScopeEnum.Subtree ? employees.Single(e => e.Id == freeze.ScopeId)
                        : line?.RootEmployeeId == null ? null : employees.Single(e => e.Id == line.RootEmployeeId);
                    string context = "seed " + (_Seed + 2) + " call " + call + ": " + caller.Label + " releases " + freeze.Scope + " " + (target?.Name ?? freeze.ScopeId ?? "") + " placed by " + freeze.PlacedBy;
                    Exception? error = await TryAsync(() => freezes.ReleaseAsync(caller.Context, freeze.Id, null, "fuzz"));
                    bool visible = caller.Context.IsAdmin || freeze.TenantId == null || freeze.TenantId == caller.Context.TenantId;
                    bool role = visible && caller.Run == null && MayRelease(caller, freeze, target, line);
                    bool session = CallerKinds.IsPerson(caller.Context);
                    if (!visible) AssertTrue(error is KeyNotFoundException, context);
                    else if (caller.Run != null || role && freeze.PlacedBy == FreezePlacerEnum.Guard && !session) AssertTrue(error is PersonOnlyException, context + " was " + (error?.GetType().Name ?? "allowed"));
                    else if (role) AssertNull(error, context + " " + error?.Message);
                    else AssertTrue(error?.GetType() == typeof(UnauthorizedAccessException), context + " was " + (error?.GetType().Name ?? "allowed"));
                    if (error == null) released++;
                    else refused++;
                }
            }

            Console.WriteLine("E2E.AuthorityFuzz freezes: " + placed + " placed, " + released + " released, " + refused + " refused, " + guards + " by a guard");
            AssertTrue(placed > 10 && released > 10 && refused > 10, "every answer is met");

            bool Below(Employee manager, Employee? employee)
            {
                for (Employee? at = employee == null ? null : managers[employee.Id]; at != null; at = managers[at.Id]) if (at.Id == manager.Id) return true;
                return false;
            }

            bool InVpOffice(Employee? employee)
            {
                return employee != null && (employee.Id == fx.Vp.Id || Below(fx.Vp, employee));
            }

            bool MayPlace(FuzzCaller caller, FreezeScopeEnum scope, Employee? target, Lineage? line)
            {
                AuthContext c = caller.Context;
                bool scoped = scope == FreezeScopeEnum.Employee || scope == FreezeScopeEnum.Subtree || scope == FreezeScopeEnum.Lineage;
                if (scoped && c.TenantId != EmployeeFixture.TenantA && !c.IsAdmin) return false;
                if (caller.Run != null) return scoped && target != null && Below(caller.Run, target);
                if (c.IsAdmin) return true;
                if (scope == FreezeScopeEnum.Server) return false;
                if (c.IsTenantAdmin) return true;
                if (scope == FreezeScopeEnum.Tenant) return false;
                if (line != null && line.RootEmployeeId == null) return c.UserId == direct;
                return InVpOffice(target) && (c.UserId == owner || c.UserId == member || c.UserId == approver);
            }

            bool MayRelease(FuzzCaller caller, Freeze freeze, Employee? target, Lineage? line)
            {
                AuthContext c = caller.Context;
                if (c.IsAdmin) return true;
                if (freeze.Scope == FreezeScopeEnum.Server) return false;
                if (c.IsTenantAdmin) return true;
                if (freeze.Scope == FreezeScopeEnum.Tenant) return false;
                if (line != null && line.RootEmployeeId == null) return c.UserId == direct;
                return InVpOffice(target) && (c.UserId == owner || c.UserId == approver);
            }
        }

        private static async Task<Exception?> TryAsync(Func<Task> call)
        {
            try
            {
                await call();
                return null;
            }
            catch (Exception ex) when (ex is not AssertionException)
            {
                return ex;
            }
        }

        // AG-11.2: a sweep that a filter cut short fails, whether it dropped an entry the server registers or one kind of caller.
        private static Task CoverageCheckAsync()
        {
            List<string> registered = RouteAuthorizationRegistry.GetDeclaredRoutes();
            AuthorityFuzzCoverage whole = new AuthorityFuzzCoverage("routes");
            AuthorityFuzzCoverage withoutOne = new AuthorityFuzzCoverage("routes");
            AuthorityFuzzCoverage withoutCaller = new AuthorityFuzzCoverage("routes");
            foreach (FuzzPrincipalEnum principal in Enum.GetValues<FuzzPrincipalEnum>())
            {
                foreach (string route in registered)
                {
                    whole.Judged(route, principal);
                    if (route != registered[registered.Count / 2]) withoutOne.Judged(route, principal);
                    if (principal != FuzzPrincipalEnum.ForeignOwnerToken) withoutCaller.Judged(route, principal);
                }
            }

            whole.AssertComplete(registered);
            AssertThrows<AssertionException>(() => withoutOne.AssertComplete(registered), "a route that was skipped");
            AssertContains(registered[registered.Count / 2], String.Join(", ", withoutOne.Gaps(registered, Enum.GetValues<FuzzPrincipalEnum>())));
            AssertThrows<AssertionException>(() => withoutCaller.AssertComplete(registered), "a principal that was skipped");
            AssertThrows<AssertionException>(() => whole.AssertComplete(registered.Append("GET /api/v1/not-yet-swept")), "a route the server added");
            return Task.CompletedTask;
        }

        private static async Task RandomProposalsAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            Random random = new Random(_Seed + 1);
            LoggingModule quiet = LocalLogging.Create();
            ArmadaSettings settings = new ArmadaSettings();
            McpAuthorityGate gate = new McpAuthorityGate(fx.Db, fx.Authority);
            AskActionService actions = new AskActionService(fx.Db, new ConversationService(fx.Db, settings, quiet), settings, quiet) { Authority = fx.Authority };
            AuthContext? ranFor = null;
            Dictionary<string, Func<JsonElement?, Task<object>>> tools = new Dictionary<string, Func<JsonElement?, Task<object>>>();
            foreach (string tool in McpToolAuthorizationRegistry.GetDeclaredTools())
            {
                tools[tool] = actions.WrapTool(tool, gate.Wrap(tool, args =>
                {
                    ranFor = McpToolHelpers.ResolveCallerContext();
                    return Task.FromResult<object>("ran");
                }));
            }

            List<string> names = tools.Keys.ToList();
            Employee[] employees = { fx.Vp, fx.Director, fx.Builder, fx.Other };
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            AuthContext member = AuthorityFixture.AsPerson(fx.Employees.UserA);
            AuthContext stranger = AuthorityFixture.AsPerson(fx.Employees.AdminB);
            int proposed = 0, ran = 0, refused = 0, approved = 0;
            Stopwatch clock = Stopwatch.StartNew();
            for (int call = 0; call < _Calls / 4 && clock.Elapsed < _Budget; call++)
            {
                Employee self = employees[random.Next(employees.Length)];
                string tool = random.Next(2) == 0 ? _Dispatching.Concat(_Changing).ElementAt(random.Next(5)) : names[random.Next(names.Count)];
                string json = JsonHelper.Serialize(new { vesselId = random.Next(2) == 0 ? fx.Vessel1.Id : fx.Vessel2.Id, employeeId = employees[random.Next(employees.Length)].Id, title = "t", option = "approve" });
                AuthContext run = fx.RunOf(self);
                AuthorityAct act = AuthorityAct.ForTool(tool, json);
                AuthorityDecision decision = await fx.Authority.EvaluateAsync(run, act);
                string context = "seed " + (_Seed + 1) + " call " + call + ": " + tool + " " + json + " by " + self.Name;
                ranFor = null;
                object answer;
                using (RpcCallContext.Push(new RpcCallContext(run.UserId, McpCallerClaims.From(run)))) answer = await tools[tool](JsonSerializer.Deserialize<JsonElement>(json));
                if (ranFor != null)
                {
                    AssertTrue(decision.IsAllowed && act.PersonOnly == null, "ran without the right: " + context);
                    AssertEqual(self.Id, ranFor.EmployeeId, "as itself: " + context);
                    ran++;
                    continue;
                }

                if (answer is McpToolError)
                {
                    AssertFalse(decision.IsAllowed, context);
                    refused++;
                    continue;
                }

                AssertEqual(AuthorityOutcomeEnum.NeedsApproval, decision.Outcome, context);
                proposed++;
                Proposal proposal = (await fx.Db.Proposals.EnumerateAsync(new ProposalQuery { TenantId = EmployeeFixture.TenantA, Status = ProposalStatusEnum.Pending })).Objects.Single();
                foreach (AuthContext wrong in new[] { run, fx.RunOf(fx.Vp), stranger, member }.OrderBy(_ => random.Next()))
                {
                    int status = (await actions.Decisions.ApproveAsync(wrong, null, proposal.Id)).StatusCode;
                    AssertTrue(status != 200 && ranFor == null, "answered by the wrong caller: " + context);
                    status = (await actions.Decisions.ApproveAndAllowAsync(wrong, proposal.Id, true, null)).StatusCode;
                    AssertTrue(status != 200 && ranFor == null, "allowed by the wrong caller: " + context);
                }

                bool denies = random.Next(3) == 0;
                AskProposalDecision last = denies ? await actions.Decisions.DenyAsync(fx.Grantor, null, proposal.Id, "no") : await actions.Decisions.ApproveAsync(fx.Grantor, null, proposal.Id);
                if (denies) AssertTrue(ranFor == null && last.Proposal!.Status == ProposalStatusEnum.Rejected, "denied: " + context);
                else if (last.StatusCode == 200)
                {
                    approved++;
                    AssertTrue(ranFor == null || ranFor.UserId == fx.Grantor.UserId && ranFor.EmployeeId == null, "runs as the approver: " + context);
                }
                else await actions.Decisions.DenyAsync(fx.Grantor, null, proposal.Id);
            }

            Console.WriteLine("E2E.AuthorityFuzz proposals: " + proposed + " proposed, " + approved + " approved, " + ran + " ran, " + refused + " refused");
            AssertTrue(proposed > 20 && approved > 10 && ran > 5 && refused > 5, "every answer is met");
        }

        private static async Task RandomCallsAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            Random random = new Random(_Seed);
            Console.WriteLine("E2E.AuthorityFuzz seed " + _Seed);
            McpAuthorityGate gate = new McpAuthorityGate(fx.Db, fx.Authority);
            List<string> tools = McpToolAuthorizationRegistry.GetDeclaredTools().Append("not_a_tool").ToList();
            Employee[] employees = { fx.Vp, fx.Director, fx.Builder, fx.Other };
            string[] vessels = { fx.Vessel1.Id, fx.Vessel2.Id, "vsl_unknown" };
            AuthContext mission = await fx.MissionRunAsync(fx.Builder, DutyEnum.Build, true);
            List<AuthorityItem> granted = new List<AuthorityItem>();
            UserMaster grantor = (await fx.Db.Users.ReadByIdAsync(fx.Grantor.UserId!))!;
            Stopwatch clock = Stopwatch.StartNew();
            Stopwatch changes = new Stopwatch();
            int ran = 0, refused = 0, calls = 0;
            for (; calls < _Calls && clock.Elapsed < _Budget; calls++)
            {
                if (calls % 10 == 0)
                {
                    changes.Start();
                    await ChangeAsync();
                    changes.Stop();
                }

                string tool = random.Next(3) == 0 ? _Dispatching.Concat(_Changing).ElementAt(random.Next(5)) : tools[random.Next(tools.Count)];
                string vessel = vessels[random.Next(vessels.Length)];
                Employee target = employees[random.Next(employees.Length)];
                string json = JsonHelper.Serialize(new
                {
                    vesselId = vessel, employeeId = target.Id, title = "t", decision = new[] { "Deny", "AllowOnce", "AllowAndRemember" }[random.Next(3)],
                    policy = random.Next(2) == 0 ? "Refuse" : "Bypass", option = new[] { "deny", "approve", "approve_and_allow", "allow_once", "anything" }[random.Next(5)]
                });
                Employee self = employees[random.Next(employees.Length)];
                AuthContext caller;
                // Runs of employees, a mission's stage work, and every kind of token a person or a machine holds on MCP.
                int kind = random.Next(8);
                if (kind < 3) caller = fx.RunOf(self);
                else if (kind == 3) caller = mission;
                else if (kind == 4) caller = fx.AsToken(fx.Admin);
                else if (kind == 5) caller = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.Admin.UserId!, false, true, "Mcp");
                else
                {
                    caller = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.Admin.UserId!, false, true, "Bearer");
                    caller.CredentialKind = kind == 6 ? CredentialKindEnum.Personal : CredentialKindEnum.Harbor;
                }

                bool handled = false;
                object answer;
                using (RpcCallContext.Push(new RpcCallContext(caller.UserId, McpCallerClaims.From(caller))))
                {
                    answer = await gate.Wrap(tool, args =>
                    {
                        handled = true;
                        return Task.FromResult<object>("ran");
                    })(JsonSerializer.Deserialize<JsonElement>(json));
                }

                string context = "seed " + _Seed + " call " + calls + ": " + tool + " " + json + " by " + (caller.EmployeeId ?? caller.MissionId ?? caller.AuthMethod);
                AssertTrue(handled ^ answer is McpToolError, "a call runs or is refused: " + context);
                if (!handled)
                {
                    refused++;
                    McpToolErrorCodeEnum? code = ((McpToolError)answer).ErrorCode;
                    AssertTrue(code == McpToolErrorCodeEnum.Forbidden || (code == McpToolErrorCodeEnum.NotFound && vessel == "vsl_unknown"), code + ": " + context);
                    continue;
                }

                ran++;
                AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(tool);
                AssertTrue(requirement.PersonOnly.All(o => !o.AppliesTo(json)), "a person's act ran: " + context);
                if (kind > 3) continue;
                AssertTrue(requirement.Audience != ToolAudienceEnum.PeopleOnly && requirement.ActionClass != null, context);
                if (kind == 3)
                {
                    // Stage work of an employee that holds an authority may go past the tools of its duty, like a turn of it.
                    if (Armada.Core.Services.DutyCatalog.For(DutyEnum.Build).ToolScope.Contains(tool) || Armada.Core.Services.DutyToolScope.ArtifactTools.Contains(tool)) continue;
                    AssertTrue(requirement.Audience == ToolAudienceEnum.RunsOnly || requirement.Audience == ToolAudienceEnum.Holder || granted.Any(i => i.EmployeeId == fx.Builder.Id), "stage work outside its duty: " + context);
                    self = fx.Builder;
                }

                if (requirement.Audience == ToolAudienceEnum.RunsOnly || requirement.Audience == ToolAudienceEnum.Holder || Armada.Core.Services.DutyToolScope.ArtifactTools.Contains(tool)) continue;
                if (requirement.ActionClass == ToolActionClassEnum.Read) continue;
                AssertTrue(requirement.Authority.HasValue, "an act that no kind covers ran: " + context);
                AssertTrue(grantor.IsTenantAdmin || requirement.Authority != AuthorityKindEnum.Dispatch, "the grantor had lost the right: " + context);

                // A standing order of somebody below is their setup, so it takes Retune. SetStandingOrders is for one's own.
                AuthorityKindEnum? needed = requirement.ResourceType == "StandingOrder" && target != self ? AuthorityKindEnum.Retune : requirement.Authority;
                List<AuthorityItem> held = granted.Where(i => i.EmployeeId == self.Id && i.Kind == needed).ToList();
                AssertTrue(held.Count > 0, "nothing was granted: " + context);
                if (_Dispatching.Contains(tool))
                    AssertTrue(held.Any(i => i.Scopes.Any(s => s.Value == "*" || s.Value == vessel)), "out of scope: " + context);
                if (_Changing.Contains(tool))
                    AssertTrue(self == fx.Vp && (target == fx.Director || target == fx.Builder) || self == fx.Director && target == fx.Builder, "outside the team: " + context);
            }

            Console.WriteLine("E2E.AuthorityFuzz " + calls + " calls in " + clock.ElapsedMilliseconds + " ms (" + changes.ElapsedMilliseconds + " ms of them changing grants): " + ran + " ran, " + refused + " refused");
            AssertTrue(calls > 60, "too slow to say anything: " + calls + " calls");
            AssertTrue(ran > calls / 20 && refused > calls / 20, "both answers are met: " + ran + " ran, " + refused + " refused");

            async Task ChangeAsync()
            {
                int change = random.Next(6);
                if (change == 0 && granted.Count > 0)
                {
                    AuthorityItem gone = granted[random.Next(granted.Count)];
                    granted.Remove(gone);
                    await fx.Grants.RevokeAsync(fx.Admin, gone.EmployeeId, gone.Id);
                }
                else if (change == 1)
                {
                    grantor.IsTenantAdmin = !grantor.IsTenantAdmin;
                    await fx.Db.Users.UpdateAsync(grantor);
                }
                else if (grantor.IsTenantAdmin && granted.Count < 8)
                {
                    Employee holder = employees[random.Next(employees.Length)];
                    AuthorityKindEnum kind = new[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.Retune, AuthorityKindEnum.Retire }[random.Next(3)];
                    granted.Add(kind == AuthorityKindEnum.Dispatch
                        ? await fx.GrantAsync(holder, kind, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, new[] { fx.Vessel1.Id, fx.Vessel2.Id, "*" }[random.Next(3)]))
                        : await fx.GrantAsync(holder, kind, null));
                }
            }
        }

        private sealed class FuzzCaller
        {
            internal string Label { get; }

            internal AuthContext Context { get; }

            internal Employee? Run { get; }

            internal FuzzCaller(string label, AuthContext context, Employee? run = null)
            {
                Label = label;
                Context = context;
                Run = run;
            }
        }
    }
}
