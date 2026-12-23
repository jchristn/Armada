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
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.8 to AG-3.11: handles, skills with reach, Agent Cards, the directory, team connections, whoami and the colleagues
    /// section of a prompt.
    /// </summary>
    public sealed class DirectorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Directory";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("handles_are_unique_and_kept", "Every employee gets a handle unique in its tenant, kept through a rename", TestTags.Positive, HandlesAsync),
                Case("handle_shape", "Handles are lowercase slugs of at most 48 characters, and a name of digits or symbols still makes one", TestTags.Negative, HandleShapeAsync),
                Case("card_is_generated", "The card says the name, the revision number, a skill per duty with an example, and an A2A address", TestTags.Positive, CardIsGeneratedAsync),
                Case("card_overrides", "A person or a manager writes over a card; a report, a mission or a bad URL is refused; empty restores it", TestTags.Negative, CardOverridesAsync),
                Case("card_lint", "The lint finds a missing description, a skill without an example and a card over the limit", TestTags.Negative, CardLintAsync),
                Case("skills_reach", "A manager writes skills for its subtree, which reach the employees below it, and nobody else", TestTags.Positive, SkillsReachAsync),
                Case("skills_refused", "A run writes no tenant-wide skill, none for employees outside its subtree, and a mission writes none", TestTags.Negative, SkillsRefusedAsync),
                Case("skills_attach_and_detach", "Skills attach to an employee by ID or name, and deleting a skill takes it off", TestTags.Positive, SkillsAttachAsync),
                Case("directory_reach", "From an employee: managers and reports Direct, cousins through the common manager, other organizations hidden", TestTags.Positive, DirectoryReachAsync),
                Case("directory_filters", "Duty, skill, tag and text filter the directory, and a page is counted", TestTags.Positive, DirectoryFiltersAsync),
                Case("directory_for_people", "A person sees every employee they may, with reach only when they name one, and Unreachable across organizations", TestTags.Positive, DirectoryForPeopleAsync),
                Case("shared_and_connected", "A shared employee and the teams a connection joins are reached Direct", TestTags.Positive, SharedAndConnectedAsync),
                Case("team_connection_rules", "Only a common manager or a person connects teams; one line, the same team twice and a stranger are refused", TestTags.Negative, TeamConnectionRulesAsync),
                Case("whoami_names_colleagues", "whoami names the managers, the direct reports and the skills of the run", TestTags.Positive, WhoAmIAsync),
                Case("prompt_section", "The colleagues section names the manager and reports, is shorter in a compact prompt, and is appended to an edited template", TestTags.Positive, PromptSectionAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Directory, Agent Cards and skills (AG-3.8 to AG-3.11)", cases);
        }

        private static async Task HandlesAsync(EmployeeFixture fx)
        {
            Employee first = await HireAsync(fx, "Payments Lead");
            Employee second = await HireAsync(fx, "payments-lead");
            Employee other = await HireAsync(fx, "Payments Lead", null, fx.AdminB);
            AssertEqual("payments-lead", first.Handle);
            AssertEqual("payments-lead-2", second.Handle);
            AssertEqual("payments-lead", other.Handle, "another tenant has its own handles");
            Employee stored = (await fx.Db.Employees.ReadAsync(first.Id))!;
            stored.Name = "Billing Lead";
            await fx.Db.Employees.UpdateAsync(stored, null, null);
            AssertEqual("payments-lead", (await fx.Db.Employees.ReadAsync(first.Id))!.Handle, "a rename keeps the handle");
            AgentCardDetail card = await new AgentCardService(fx.Db).ReadAsync(fx.AdminA, "payments-lead");
            AssertEqual(first.Id, card.EmployeeId, "a card is read by handle");
        }

        private static Task HandleShapeAsync(EmployeeFixture fx)
        {
            AssertEqual("e-42-answers", EmployeeHandles.FromName("42 Answers!"));
            AssertEqual("employee", EmployeeHandles.FromName("***"));
            AssertEqual(EmployeeHandles.MaxLength, EmployeeHandles.FromName(new string('a', 80)).Length);
            AssertTrue(EmployeeHandles.IsValid("judge-2"));
            AssertFalse(EmployeeHandles.IsValid("Judge"), "uppercase");
            AssertFalse(EmployeeHandles.IsValid("judge--2"), "double hyphen");
            AssertFalse(EmployeeHandles.IsValid("judge-"), "trailing hyphen");
            AssertEqual("judge-3", EmployeeHandles.FirstFree("judge", new HashSet<string> { "judge", "judge-2" }));
            return Task.CompletedTask;
        }

        private static async Task CardIsGeneratedAsync(EmployeeFixture fx)
        {
            Employee judge = await HireAsync(fx, "Payments Judge", null, null, new List<DutyEnum> { DutyEnum.Judge, DutyEnum.Test }, "Reviews payment changes.");
            AgentCardService cards = new AgentCardService(fx.Db);
            AgentCardDetail detail = await cards.ReadAsync(fx.AdminA, judge.Id);
            AssertEqual("Payments Judge", detail.Card.Name);
            AssertEqual("Reviews payment changes.", detail.Card.Description);
            AssertEqual("1", detail.Card.Version, "the number of the active revision");
            AssertEqual(EmployeeExposureEnum.None, detail.Exposure, "nobody raised the exposure");
            AssertEqual("duty-judge,duty-test", String.Join(",", detail.Card.Skills.Select(s => s.Id).OrderBy(i => i, StringComparer.Ordinal)));
            AssertTrue(detail.Card.Skills.All(s => s.Examples != null && s.Examples.Count == 1), "each duty has an example");
            AssertEqual("http://localhost:7890/a2a/" + EmployeeFixture.TenantA + "/payments-judge", detail.Card.SupportedInterfaces[0].Url);
            AssertEqual("JSONRPC,HTTP+JSON", String.Join(",", detail.Card.SupportedInterfaces.Select(i => i.ProtocolBinding)));
            AssertTrue(detail.Lint.Passed, "lint: " + String.Join(" | ", detail.Lint.Findings.Select(f => f.Message)));
            string json = AgentCardService.ToJson(detail.Card);
            AssertContains("\"supportedInterfaces\"", json);
            AssertContains("\"protocolVersion\":\"1.0\"", json);
            AssertFalse(json.Contains("\"iconUrl\"", StringComparison.Ordinal), "unset fields are left out");

            Employee stored = (await fx.Db.Employees.ReadAsync(judge.Id))!;
            stored.Description = "Reviews every payment change.";
            await fx.Employees.UpdateAsync(fx.AdminA, judge.Id, new EmployeeUpdateRequest { Description = stored.Description }, null);
            AgentCardDetail after = await cards.ReadAsync(fx.AdminA, judge.Id);
            AssertEqual("2", after.Card.Version, "a new revision is a new card version");
            AssertEqual("Reviews every payment change.", after.Card.Description);
        }

        private static async Task CardOverridesAsync(EmployeeFixture fx)
        {
            Employee manager = await HireAsync(fx, "Manager");
            Employee report = await HireAsync(fx, "Report", manager, null, new List<DutyEnum> { DutyEnum.Build });
            AgentCardService cards = new AgentCardService(fx.Db);
            AgentCardOverrides overrides = new AgentCardOverrides
            {
                Description = "Builds payment features.",
                DocumentationUrl = "https://example.com/report",
                Skills = new List<AgentCardSkillOverride>
                {
                    new AgentCardSkillOverride { Id = "duty-build", Examples = new List<string> { "Add idempotency keys" } },
                    new AgentCardSkillOverride { Id = "ledger", Name = "Ledger work", Description = "Changes the ledger safely.", Examples = new List<string> { "Fix rounding" } }
                }
            };
            AgentCardDetail byPerson = await cards.UpdateAsync(fx.AdminA, report.Id, overrides);
            AssertEqual("Builds payment features.", byPerson.Card.Description);
            AssertEqual("Add idempotency keys", byPerson.Card.Skills.Single(s => s.Id == "duty-build").Examples![0]);
            AssertEqual("Ledger work", byPerson.Card.Skills.Single(s => s.Id == "ledger").Name, "a new Id adds a skill");

            AgentCardDetail byManager = await cards.UpdateAsync(Run(fx, manager), report.Id, new AgentCardOverrides { Skills = new List<AgentCardSkillOverride> { new AgentCardSkillOverride { Id = "duty-build", Hidden = true } } });
            AssertEqual(0, byManager.Card.Skills.Count, "a hidden skill is left off");
            AssertEqual(1, byManager.Lint.Findings.Count(f => f.Code == AgentCardLintCodeEnum.NoSkills));

            await AssertThrowsAsync<UnauthorizedAccessException>(() => cards.UpdateAsync(Run(fx, report), manager.Id, new AgentCardOverrides()), "a report");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => cards.UpdateAsync(Run(fx, report), report.Id, new AgentCardOverrides()), "its own card");
            AuthContext mission = Run(fx, manager);
            mission.MissionId = "msn_any";
            await AssertThrowsAsync<UnauthorizedAccessException>(() => cards.UpdateAsync(mission, report.Id, new AgentCardOverrides()), "a mission");
            await AssertThrowsAsync<ArgumentException>(() => cards.UpdateAsync(fx.AdminA, report.Id, new AgentCardOverrides { IconUrl = "javascript:alert(1)" }), "a bad URL");
            await AssertThrowsAsync<ArgumentException>(() => cards.UpdateAsync(fx.AdminA, report.Id, new AgentCardOverrides { DefaultInputModes = new List<string> { "not a type" } }), "a bad media type");
            await AssertThrowsAsync<KeyNotFoundException>(() => cards.ReadAsync(fx.AdminB, report.Id), "another tenant");

            AgentCardDetail restored = await cards.UpdateAsync(fx.AdminA, report.Id, new AgentCardOverrides());
            AssertEqual("duty-build", restored.Card.Skills.Single().Id, "an empty set restores the generated card");
            AssertNull(restored.Card.DocumentationUrl);
        }

        private static async Task CardLintAsync(EmployeeFixture fx)
        {
            Employee bare = await HireAsync(fx, "Bare", null, null, new List<DutyEnum> { DutyEnum.Build });
            Skill skill = await new SkillService(fx.Db).CreateAsync(fx.AdminA, new Skill { Name = "Ledger", Content = "Balance it.", Scope = ScopeEnum.TenantWide });
            await new EmployeeSkillService(fx.Db).SetAsync(fx.AdminA, bare.Id, new EmployeeSkillsRequest { Skills = new List<string> { "Ledger" } });
            AgentCardDetail detail = await new AgentCardService(fx.Db).ReadAsync(fx.AdminA, bare.Id);
            AssertFalse(detail.Lint.Passed);
            AssertEqual(1, detail.Lint.Findings.Count(f => f.Code == AgentCardLintCodeEnum.MissingDescription), "no description");
            AssertEqual("skill-" + skill.Id, detail.Lint.Findings.Single(f => f.Code == AgentCardLintCodeEnum.SkillWithoutExample).Field, "the skill has no example");
            AssertContains("Bare", detail.Card.Description, "a sentence stands in for the missing description");

            AgentCard big = detail.Card;
            big.Description = new string('x', AgentCardService.MaxCardBytes + 1);
            AgentCardLint over = AgentCardService.Lint(big, false);
            AssertEqual(1, over.Findings.Count(f => f.Code == AgentCardLintCodeEnum.OverSizeLimit));
            AssertTrue(over.SizeBytes > over.LimitBytes);
        }

        private static async Task SkillsReachAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee director = await HireAsync(fx, "Director", vp);
            Employee builder = await HireAsync(fx, "Builder", director);
            Employee peer = await HireAsync(fx, "Peer", vp);
            SkillService skills = new SkillService(fx.Db);
            Skill subtree = await skills.CreateAsync(Run(fx, vp), new Skill { Name = "Payments style", Content = "Use minor units.", Reach = SkillReachEnum.Subtree, ReachEmployeeId = director.Id });
            Skill single = await skills.CreateAsync(Run(fx, vp), new Skill { Name = "Peer only", Content = "Only you.", Reach = SkillReachEnum.Employee, ReachEmployeeId = peer.Id });
            AssertEqual(vp.Id, subtree.CreatedByEmployeeId);
            EmployeeSkillService employeeSkills = new EmployeeSkillService(fx.Db);
            AssertEqual("Payments style", Names(await employeeSkills.EffectiveAsync(director)), "the top of the subtree");
            AssertEqual("Payments style", Names(await employeeSkills.EffectiveAsync(builder)), "below it");
            AssertEqual("Peer only", Names(await employeeSkills.EffectiveAsync(peer)));
            AssertEqual("", Names(await employeeSkills.EffectiveAsync(vp)), "the writer is above the subtree");

            Skill changed = await skills.UpdateAsync(Run(fx, vp), single.Id, new Skill { Name = "Peer only", Content = "Now for the director.", Active = true, Reach = SkillReachEnum.Employee, ReachEmployeeId = director.Id });
            AssertEqual(director.Id, changed.ReachEmployeeId);
            await skills.DeleteAsync(Run(fx, vp), subtree.Id);
            AssertEqual("Peer only", Names(await employeeSkills.EffectiveAsync(director)), "the deleted skill is gone");
        }

        private static async Task SkillsRefusedAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee director = await HireAsync(fx, "Director", vp);
            Employee other = await HireAsync(fx, "Other");
            SkillService skills = new SkillService(fx.Db);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => skills.CreateAsync(Run(fx, vp), new Skill { Name = "Everyone", Content = "x" }), "tenant-wide");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => skills.CreateAsync(Run(fx, vp), new Skill { Name = "Outside", Content = "x", Reach = SkillReachEnum.Subtree, ReachEmployeeId = other.Id }), "outside its subtree");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => skills.CreateAsync(Run(fx, vp), new Skill { Name = "Self", Content = "x", Reach = SkillReachEnum.Employee, ReachEmployeeId = vp.Id }), "itself");
            AuthContext mission = Run(fx, vp);
            mission.MissionId = "msn_any";
            await AssertThrowsAsync<UnauthorizedAccessException>(() => skills.CreateAsync(mission, new Skill { Name = "Mission", Content = "x", Reach = SkillReachEnum.Subtree, ReachEmployeeId = director.Id }), "a mission");
            Skill personal = await skills.CreateAsync(fx.AdminA, new Skill { Name = "Person's", Content = "x", Scope = ScopeEnum.TenantWide });
            await AssertThrowsAsync<UnauthorizedAccessException>(() => skills.UpdateAsync(Run(fx, vp), personal.Id, personal), "a person's tenant-wide skill");
            await AssertThrowsAsync<ArgumentException>(() => skills.CreateAsync(fx.AdminA, new Skill { Name = "No one", Content = "x", Reach = SkillReachEnum.Subtree }), "a reach with no employee");
            await AssertThrowsAsync<ArgumentException>(() => skills.CreateAsync(fx.AdminB, new Skill { Name = "Foreign", Content = "x", Reach = SkillReachEnum.Employee, ReachEmployeeId = vp.Id }), "an employee of another tenant");
        }

        private static async Task SkillsAttachAsync(EmployeeFixture fx)
        {
            Employee manager = await HireAsync(fx, "Manager");
            Employee report = await HireAsync(fx, "Report", manager);
            SkillService skills = new SkillService(fx.Db);
            Skill a = await skills.CreateAsync(fx.AdminA, new Skill { Name = "Alpha", Content = "a", Scope = ScopeEnum.TenantWide });
            Skill b = await skills.CreateAsync(fx.AdminA, new Skill { Name = "Beta", Content = "b", Scope = ScopeEnum.TenantWide });
            EmployeeSkillService employeeSkills = new EmployeeSkillService(fx.Db);
            EmployeeSkills set = await employeeSkills.SetAsync(Run(fx, manager), report.Id, new EmployeeSkillsRequest { Skills = new List<string> { a.Id, "beta" } });
            AssertEqual("Alpha,Beta", String.Join(",", set.Attached.Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal)));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => employeeSkills.SetAsync(Run(fx, report), manager.Id, new EmployeeSkillsRequest()), "a report");
            await AssertThrowsAsync<KeyNotFoundException>(() => employeeSkills.SetAsync(fx.AdminA, report.Id, new EmployeeSkillsRequest { Skills = new List<string> { "Gamma" } }), "an unknown skill");
            await skills.DeleteAsync(fx.AdminA, b.Id);
            AssertEqual("Alpha", String.Join(",", (await employeeSkills.ReadAsync(fx.AdminA, report.Id)).Attached.Select(s => s.Name)), "deleting takes it off");
            AssertEqual(1, (await fx.Db.EmployeeSkills.ReadSkillIdsAsync(report.Id)).Count);
        }

        private static async Task DirectoryReachAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee left = await HireAsync(fx, "Left", vp);
            Employee right = await HireAsync(fx, "Right", vp);
            Employee leftA = await HireAsync(fx, "Left A", left);
            Employee rightA = await HireAsync(fx, "Right A", right);
            await HireAsync(fx, "Other root");
            EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
            EnumerationResult<DirectoryEntry> page = await directory.SearchAsync(Run(fx, leftA), new DirectorySearchRequest { MaxResults = 50 });
            Dictionary<string, DirectoryEntry> byName = page.Objects.ToDictionary(e => e.Name);
            AssertFalse(byName.ContainsKey("Other root"), "another organization is not shown to a run");
            AssertEqual(DirectoryReachEnum.Self, byName["Left A"].Reach!.Kind);
            AssertEqual(DirectoryLineEnum.Manager, byName["Left"].Reach!.Line);
            AssertEqual(DirectoryLineEnum.Manager, byName["VP"].Reach!.Line, "every manager up the chain");
            AssertEqual(DirectoryReachEnum.ThroughManager, byName["Right A"].Reach!.Kind);
            AssertEqual(vp.Id, byName["Right A"].Reach!.ViaEmployeeId, "through the common manager");
            AssertFalse(byName["Right A"].Full, "a cousin is not read in full");
            AssertTrue(byName["Left"].Full, "a manager is read in full");
            AssertEqual("Left A", page.Objects[0].Name, "Self comes first");
            EnumerationResult<DirectoryEntry> fromVp = await directory.SearchAsync(Run(fx, vp), new DirectorySearchRequest { MaxResults = 50 });
            AssertTrue(fromVp.Objects.Where(e => e.Name != "VP").All(e => e.Reach!.Line == DirectoryLineEnum.Report), "the whole subtree is below the top");
            AssertEqual(rightA.Id, fromVp.Objects.Single(e => e.Name == "Right A").EmployeeId);
            AssertEqual(left.Id, byName["Left A"].ManagerEmployeeId);
        }

        private static async Task DirectoryFiltersAsync(EmployeeFixture fx)
        {
            Employee lead = await HireAsync(fx, "Lead", null, null, new List<DutyEnum> { DutyEnum.Plan });
            Employee judge = await HireAsync(fx, "Payments Judge", lead, null, new List<DutyEnum> { DutyEnum.Judge }, "Reviews ledger changes.");
            await HireAsync(fx, "Builder", lead, null, new List<DutyEnum> { DutyEnum.Build });
            await new SkillService(fx.Db).CreateAsync(fx.AdminA, new Skill { Name = "Security review", Category = "Security", Content = "Check auth.", Reach = SkillReachEnum.Employee, ReachEmployeeId = judge.Id });
            EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
            AuthContext run = Run(fx, lead);
            AssertEqual("Payments Judge", await NamesAsync(directory, run, new DirectorySearchRequest { Duty = DutyEnum.Judge }), "duty");
            AssertEqual("Payments Judge", await NamesAsync(directory, run, new DirectorySearchRequest { Skill = "security review" }), "skill by name");
            AssertEqual("Payments Judge", await NamesAsync(directory, run, new DirectorySearchRequest { Tag = "Security" }), "tag from the category");
            AssertEqual("Builder", await NamesAsync(directory, run, new DirectorySearchRequest { Tag = "build" }), "tag from the duty");
            AssertEqual("Payments Judge", await NamesAsync(directory, run, new DirectorySearchRequest { Text = "ledger reviews" }), "every word");
            AssertEqual("", await NamesAsync(directory, run, new DirectorySearchRequest { Text = "ledger builder" }), "one word missing");
            EnumerationResult<DirectoryEntry> page = await directory.SearchAsync(run, new DirectorySearchRequest { MaxResults = 1 });
            AssertEqual(3, (int)page.TotalRecords);
            AssertEqual(1, page.Objects.Count);
        }

        private static async Task DirectoryForPeopleAsync(EmployeeFixture fx)
        {
            Employee a = await HireAsync(fx, "Org A");
            Employee b = await HireAsync(fx, "Org B");
            await HireAsync(fx, "Elsewhere", null, fx.AdminB);
            EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
            EnumerationResult<DirectoryEntry> all = await directory.SearchAsync(fx.AdminA, new DirectorySearchRequest());
            AssertEqual("Org A,Org B", String.Join(",", all.Objects.Select(e => e.Name)), "the caller's tenant only");
            AssertTrue(all.Objects.All(e => e.Reach == null && e.Full), "no viewpoint, read in full");
            EnumerationResult<DirectoryEntry> from = await directory.SearchAsync(fx.AdminA, new DirectorySearchRequest { From = a.Id });
            AssertEqual(DirectoryReachEnum.Unreachable, from.Objects.Single(e => e.EmployeeId == b.Id).Reach!.Kind);
            await AssertThrowsAsync<KeyNotFoundException>(() => directory.SearchAsync(fx.AdminB, new DirectorySearchRequest { From = a.Id }), "a viewpoint in another tenant");
        }

        private static async Task SharedAndConnectedAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee left = await HireAsync(fx, "Left", vp);
            Employee right = await HireAsync(fx, "Right", vp);
            Employee leftA = await HireAsync(fx, "Left A", left);
            Employee rightA = await HireAsync(fx, "Right A", right);
            Employee helper = await HireAsync(fx, "Helper");
            Employee stored = (await fx.Db.Employees.ReadAsync(helper.Id))!;
            stored.Shared = true;
            await fx.Db.Employees.UpdateAsync(stored, null, null);
            EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
            Dictionary<string, DirectoryEntry> before = (await directory.SearchAsync(Run(fx, leftA), new DirectorySearchRequest { MaxResults = 50 })).Objects.ToDictionary(e => e.Name);
            AssertEqual(DirectoryLineEnum.Shared, before["Helper"].Reach!.Line, "a shared employee of another organization");
            AssertTrue(before["Helper"].Full);
            TeamConnection connection = await new TeamConnectionService(fx.Db).CreateAsync(Run(fx, vp), new TeamConnectionRequest { FirstEmployeeId = left.Id, SecondEmployeeId = right.Id, Reason = "billing" });
            Dictionary<string, DirectoryEntry> after = (await directory.SearchAsync(Run(fx, leftA), new DirectorySearchRequest { MaxResults = 50 })).Objects.ToDictionary(e => e.Name);
            AssertEqual(DirectoryLineEnum.TeamConnection, after["Right A"].Reach!.Line);
            AssertEqual(connection.Id, after["Right A"].Reach!.TeamConnectionId);
            AssertEqual(left.Id, after["Right A"].Reach!.ViaEmployeeId, "the caller's side");
            AssertTrue(after["Right A"].Full, "a connected employee is read in full");
            AssertEqual(rightA.Id, after["Right A"].EmployeeId);
        }

        private static async Task TeamConnectionRulesAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee left = await HireAsync(fx, "Left", vp);
            Employee right = await HireAsync(fx, "Right", vp);
            Employee leftA = await HireAsync(fx, "Left A", left);
            Employee other = await HireAsync(fx, "Other");
            TeamConnectionService connections = new TeamConnectionService(fx.Db);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => connections.CreateAsync(Run(fx, left), new TeamConnectionRequest { FirstEmployeeId = leftA.Id, SecondEmployeeId = right.Id }), "not above both");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => connections.CreateAsync(Run(fx, vp), new TeamConnectionRequest { FirstEmployeeId = left.Id, SecondEmployeeId = other.Id }), "another organization is a person's");
            await AssertThrowsAsync<ArgumentException>(() => connections.CreateAsync(fx.AdminA, new TeamConnectionRequest { FirstEmployeeId = left.Id, SecondEmployeeId = leftA.Id }), "one line");
            await AssertThrowsAsync<ArgumentException>(() => connections.CreateAsync(fx.AdminA, new TeamConnectionRequest { FirstEmployeeId = left.Id, SecondEmployeeId = left.Id }), "the same team");
            TeamConnection made = await connections.CreateAsync(Run(fx, vp), new TeamConnectionRequest { FirstEmployeeId = right.Id, SecondEmployeeId = left.Id });
            AssertStartsWith("tcn_", made.Id);
            AssertEqual("Left", made.FirstEmployeeName == "Left" ? made.FirstEmployeeName : made.SecondEmployeeName);
            await AssertThrowsAsync<DuplicateEntityException>(() => connections.CreateAsync(fx.AdminA, new TeamConnectionRequest { FirstEmployeeId = left.Id, SecondEmployeeId = right.Id }), "twice, either way round");
            TeamConnection across = await connections.CreateAsync(fx.AdminA, new TeamConnectionRequest { FirstEmployeeId = vp.Id, SecondEmployeeId = other.Id });
            AssertEqual(2, (int)(await connections.EnumerateAsync(fx.AdminA, new TeamConnectionEnumerateRequest())).TotalRecords);
            AssertEqual(2, (int)(await connections.EnumerateAsync(fx.AdminA, new TeamConnectionEnumerateRequest { EmployeeId = leftA.Id })).TotalRecords, "both reach an employee below them");
            AssertEqual(1, (int)(await connections.EnumerateAsync(fx.AdminA, new TeamConnectionEnumerateRequest { EmployeeId = other.Id })).TotalRecords);
            AssertEqual(0, (int)(await connections.EnumerateAsync(fx.AdminB, new TeamConnectionEnumerateRequest())).TotalRecords, "another tenant");
            await AssertThrowsAsync<KeyNotFoundException>(() => connections.ReadAsync(fx.AdminB, across.Id), "another tenant reads none");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => connections.DeleteAsync(Run(fx, left), made.Id), "a stranger to it");
            await connections.DeleteAsync(Run(fx, vp), made.Id);
            await AssertThrowsAsync<KeyNotFoundException>(() => connections.ReadAsync(fx.AdminA, made.Id), "removed");
        }

        private static async Task WhoAmIAsync(EmployeeFixture fx)
        {
            Employee vp = await HireAsync(fx, "VP");
            Employee director = await HireAsync(fx, "Director", vp);
            await HireAsync(fx, "Builder", director);
            await HireAsync(fx, "Tester", director);
            await new SkillService(fx.Db).CreateAsync(Run(fx, vp), new Skill { Name = "Team style", Content = "x", Reach = SkillReachEnum.Subtree, ReachEmployeeId = director.Id });
            EmployeeSelf self = new EmployeeSelf { Employee = director };
            await new EmployeeDirectoryService(fx.Db).DescribeSelfAsync(self);
            AssertEqual("VP", String.Join(",", self.Managers.Select(m => m.Name)));
            AssertEqual("Builder,Tester", String.Join(",", self.DirectReports.Select(m => m.Name)));
            AssertEqual("Team style", String.Join(",", self.Skills));
        }

        private static async Task PromptSectionAsync(EmployeeFixture fx)
        {
            Employee lead = await HireAsync(fx, "Lead");
            Employee worker = await HireAsync(fx, "Worker One", lead, null, new List<DutyEnum> { DutyEnum.Build });
            for (int i = 0; i < 4; i++) await HireAsync(fx, "Helper " + i, worker);
            EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
            Mission mission = new Mission("Do it") { TenantId = EmployeeFixture.TenantA, EmployeeId = worker.Id };
            string full = await directory.RenderPromptSectionAsync(mission, PromptVariantEnum.Current);
            AssertContains(EmployeeDirectoryService.PromptHeading, full);
            AssertContains("- Manager: Lead", full);
            AssertContains("- Reports to you: Helper 3", full);
            AssertContains("find_employees", full);
            string compact = await directory.RenderPromptSectionAsync(mission, PromptVariantEnum.Compact);
            AssertContains("and 2 more", compact, "a compact prompt names three");
            AssertEqual("", await directory.RenderPromptSectionAsync(new Mission("No employee") { TenantId = EmployeeFixture.TenantA }, PromptVariantEnum.Current));
            AssertEqual("", await directory.RenderPromptSectionAsync(new Mission("Alone") { TenantId = EmployeeFixture.TenantA, EmployeeId = (await HireAsync(fx, "Alone")).Id }, PromptVariantEnum.Current), "nobody to name");

            AssertEqual("Body\n" + full.TrimStart('\n') + "\n", "Body\n" + EmployeeDirectoryService.EnsurePromptSection("Body", "An edited template", full).Substring("Body".Length).TrimStart('\n'), "appended to an edited template");
            AssertEqual("Body", EmployeeDirectoryService.EnsurePromptSection("Body", "Has " + EmployeeDirectoryService.PromptPlaceholder, full), "a template with the placeholder places it");
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create(true));
            foreach (string name in new[] { "employee.worker", "employee.judge", "employee.architect", "employee.worker.lean", "employee.worker.compact" })
            {
                string? content = templates.GetEmbeddedDefault(name);
                if (content == null) continue;
                AssertContains(EmployeeDirectoryService.PromptPlaceholder, content, name);
            }
        }

        private static async Task<Employee> HireAsync(EmployeeFixture fx, string name, Employee? manager = null, AuthContext? caller = null, List<DutyEnum>? duties = null, string? description = null)
        {
            Employee employee = new Employee(name, "employee.worker") { ParentEmployeeId = manager?.Id, Description = description };
            if (duties != null) employee.Duties = duties;
            EmployeeWriteResult result = await fx.Employees.CreateAsync(caller ?? fx.AdminA, employee);
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, "create " + name + ": " + result.Message);
            return result.Employee!;
        }

        private static AuthContext Run(EmployeeFixture fx, Employee employee)
        {
            AuthContext run = AuthContext.Authenticated(employee.TenantId!, fx.AdminA.UserId!, false, true, "Test");
            run.EmployeeId = employee.Id;
            return run;
        }

        private static string Names(List<Skill> skills)
        {
            return String.Join(",", skills.Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal));
        }

        private static async Task<string> NamesAsync(EmployeeDirectoryService directory, AuthContext caller, DirectorySearchRequest request)
        {
            return String.Join(",", (await directory.SearchAsync(caller, request)).Objects.Select(e => e.Name).OrderBy(n => n, StringComparer.Ordinal));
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
