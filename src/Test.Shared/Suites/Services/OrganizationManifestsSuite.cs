namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.12, AG-3.15, AG-3.32: organization manifests read with their lines, write and read back, match their JSON Schema,
    /// and the hand-written examples validate; an apply by a person and by a run, and organization advice.
    /// </summary>
    public sealed class OrganizationManifestsSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.OrganizationManifests";
        private const string _Head = "apiVersion: armada.organization/v1\nkind: Organization\n";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<string> unit = new List<string> { TestTags.Positive };
            List<string> negative = new List<string> { TestTags.Negative };
            List<string> stored = new List<string> { TestTags.Positive, TestTags.Database };
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(_Suite, "errors_name_the_line", "A broken manifest is refused with the line of each error and what to do", ct => ErrorsAsync(), tags: negative),
                new TestCaseDescriptor(_Suite, "writes_and_reads_back", "A manifest written out reads back the same, instructions and odd text included, and starts with the schema comment", ct => RoundTripAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "schema_matches_the_reader", "The JSON Schema names the fields and values the reader takes, at every level", ct => SchemaAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "hand_written_examples_validate", "AG-3.32: every manifest in docs/ORG_MANIFESTS.md, GETTING_STARTED.md and examples/organizations validates", ct => ExamplesAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "person_applies_and_reverts", "A person's apply hires, changes and moves with revisions of origin Manifest, lists asks for authority on the checklist, applies twice as once, and reverts", PersonAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "missing_skill_and_no_instructions", "A skill the Admiral lacks goes on the checklist and is attached by the next apply; an entry without instructions is hired for a duty that has no template of its own", SkillAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "run_files_what_it_may_not_do", "A run of an employee without Hire and Retune files every step as one request, and never creates an executive", RunAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "executive_asks_first", "AG-12.4: a person whose client needs an elevation is asked before anything is written, and the apply then creates the executive and its team", ExecutiveAsksFirstAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "standing_orders_and_envelopes", "Standing orders and envelopes are set, exported, applied twice as once, changed and reverted, and a run without authority asks for them", WorkAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "template_fills_the_entry", "An entry that names an employee template gets its title, duties and instructions, and an unknown template is an error on its line", TemplateAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "earlier_built_in_names", "A manifest from before the company structure finds the built-in employees by their earlier names", EarlierNamesAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "export_leaves_remote_out", "AG-3.33: a remote employee is not exported as a local one, and the notes name it", RemoteLeftOutAsync, tags: stored),
                new TestCaseDescriptor(_Suite, "advice", "Advice names idle employees, two with the same definition and one no captain may serve, and a run sees only its subtree", AdviceAsync, tags: stored)
            };
            return new TestSuiteDescriptor(_Suite, "Organization manifests and advice (AG-3.12, AG-3.15)", cases);
        }

        private static Task ErrorsAsync()
        {
            Refused("", "is empty");
            Refused("employees: []\n", "apiVersion is missing", 1);
            Refused("apiVersion: armada.organization/v2\nkind: Organization\nemployees: []\n", "another release of Armada", 1);
            Refused("apiVersion: v1\nkind: Organization\nemployees: []\n", "is not an organization manifest", 1);
            Refused("apiVersion: armada.organization/v1\nemployees: []\n", "kind is missing");
            Refused(_Head + "employees:\n  - name: A\n    naem: B\n", "Did you mean name?", 5);
            Refused(_Head + "employees:\n  - name: A\n    duties: [Bild]\n", "Build", 5);
            Refused(_Head + "employees:\n  - name: A\n  - name: a\n", "the first is on line 4", 5);
            Refused(_Head + "employees:\n  - name: A\n    manager: B\n  - name: B\n    manager: A\n", "go round in a circle", 5);
            Refused(_Head + "employees:\n  - name: A\n    executive: true\n    manager: B\n  - name: B\n", "executive", 6);
            Refused(_Head + "employees:\n  - name: A\n    standingOrders:\n      - title: Watch\n", "has no objective", 6);
            Refused(_Head + "employees:\n  - name: A\n    envelope:\n      - duty: Build\n", "sets no limit", 6);
            Refused(_Head + "employees:\n  - name: A\n    envelope:\n      - maxFiles: 0\n", "between 1 and", 6);
            Refused(_Head + "employees:\n  - name: A\n   title: x\n", "not valid YAML", 5);
            Refused(_Head + "employees:\n  - name: A\n    routing:\n      captainPriorities:\n        - {}\n", "matches every captain", 7);
            Refused(_Head + "employees:\n  - name: A\nteamConnections:\n  - between: [A]\n", "two employees");
            return Task.CompletedTask;
        }

        private static void Refused(string text, string expected, int line = 0)
        {
            ManifestDocument document = ManifestYamlReader.Read(text);
            AssertFalse(document.Valid, "refused: " + expected);
            ManifestValidationError? error = document.Errors.FirstOrDefault(e => e.Message.Contains(expected, StringComparison.Ordinal));
            AssertNotNull(error, "an error says " + expected + "; got: " + String.Join(" | ", document.Errors.Select(e => e.Line + ": " + e.Message)));
            if (line > 0) AssertEqual(line, error!.Line, "line of: " + expected);
        }

        private static Task RoundTripAsync()
        {
            OrganizationManifest manifest = new OrganizationManifest { Name = "Team: one", Description = "# not a comment" };
            manifest.Employees.Add(new ManifestEmployee { Name = "Lead", Title = "yes", Executive = true, Duties = new List<DutyEnum> { DutyEnum.Plan } });
            manifest.Employees.Add(new ManifestEmployee
            {
                Name = "Builder: two",
                Manager = "Lead",
                Shared = true,
                Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Test },
                PromptTemplate = "custom.builder",
                Instructions = "Line one\n  indented: yes\n\n- a list\n\"quoted\" and 'single'\n",
                Routing = new ManifestRouting
                {
                    DefaultCaptain = "fast one",
                    SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                    CaptainPriorities = new List<ManifestCaptainMatcher> { new ManifestCaptainMatcher { Runtime = AgentRuntimeEnum.ClaudeCode, MinimumTier = CaptainTierEnum.Standard }, new ManifestCaptainMatcher { Login = "work, account" } },
                    StageBudgetMinutes = 30
                },
                Authority = new List<ManifestAuthorityRequest> { new ManifestAuthorityRequest { Kind = AuthorityKindEnum.Dispatch, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Fleet, "*") }, Delegable = true, Reason = "Follow-up: work" } }
            });
            manifest.Employees.Add(new ManifestEmployee { Name = "Tail", Manager = "Lead", Instructions = "no newline at the end", Retired = true });
            string text = ManifestYamlWriter.Write(manifest);
            AssertTrue(text.StartsWith("# yaml-language-server: $schema=" + ManifestYamlWriter.SchemaUrl, StringComparison.Ordinal), "schema comment");
            AssertEqual(text, ManifestYamlWriter.Write(manifest), "the same manifest writes the same text");
            ManifestDocument document = ManifestYamlReader.Read(text);
            AssertTrue(document.Valid, String.Join(" | ", document.Errors.Select(e => e.Line + ": " + e.Message)) + "\n" + text);
            OrganizationManifest back = document.Manifest!;
            AssertEqual("Team: one", back.Name);
            AssertEqual("# not a comment", back.Description);
            AssertEqual(3, back.Employees.Count);
            ManifestEmployee builder = back.Employees[1];
            AssertEqual("Builder: two", builder.Name);
            AssertEqual(manifest.Employees[1].Instructions, builder.Instructions, "instructions keep every character");
            AssertEqual("no newline at the end", back.Employees[2].Instructions);
            AssertTrue(back.Employees[2].Retired, "retired");
            AssertTrue(back.Employees[0].Executive && builder.Shared, "flags");
            AssertEqual("Build,Test", String.Join(",", builder.Duties));
            AssertEqual("fast one", builder.Routing!.DefaultCaptain);
            AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, builder.Routing.SelectionStrategy);
            AssertEqual(CaptainTierEnum.Standard, builder.Routing.CaptainPriorities[0].MinimumTier);
            AssertEqual("work, account", builder.Routing.CaptainPriorities[1].Login);
            AssertEqual(30, builder.Routing.StageBudgetMinutes);
            AssertEqual("Follow-up: work", builder.Authority.Single().Reason);
            AssertEqual("*", builder.Authority.Single().Scopes.Single().Value);
            AssertTrue(builder.Authority.Single().Delegable, "delegable");
            AssertTrue(document.LineOf("employees[1]") > document.LineOf("employees[0]"), "lines are kept");
            return Task.CompletedTask;
        }

        private static Task SchemaAsync()
        {
            string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", "schemas", "organization-manifest.v1.schema.json");
            SchemaNode schema = JsonSerializer.Deserialize<SchemaNode>(File.ReadAllText(path))!;
            AssertEqual(OrganizationManifest.CurrentApiVersion, schema.Properties!["apiVersion"].Const);
            Same(ManifestFields.Document, schema, "document");
            Same(ManifestFields.Employee, schema.Defs!["employee"], "employee");
            Same(ManifestFields.Routing, schema.Defs["routing"], "routing");
            Same(ManifestFields.Matcher, schema.Defs["matcher"], "matcher");
            Same(ManifestFields.Authority, schema.Defs["authority"], "authority");
            Same(ManifestFields.Scope, schema.Defs["scope"], "scope");
            Same(ManifestFields.TeamConnection, schema.Defs["teamConnection"], "teamConnection");
            Same(ManifestFields.StandingOrder, schema.Defs["standingOrder"], "standingOrder");
            Same(ManifestFields.Envelope, schema.Defs["envelope"], "envelope");
            Values<StandingOrderScheduleEnum>(schema.Defs["standingOrder"].Properties!["schedule"].Enum, "schedule");
            Values<StandingOrderActionEnum>(schema.Defs["standingOrder"].Properties!["action"].Enum, "action");
            Values<WakeCatchUpEnum>(schema.Defs["standingOrder"].Properties!["catchUp"].Enum, "catchUp");
            Values<DutyEnum>(schema.Defs["envelope"].Properties!["duty"].Enum, "envelope duty");
            Values<CaptainTierEnum>(schema.Defs["envelope"].Properties!["tier"].Enum, "envelope tier");
            Values<DutyEnum>(schema.Defs["employee"].Properties!["duties"].Items!.Enum, "duties");
            Values<AgentRuntimeEnum>(schema.Defs["matcher"].Properties!["runtime"].Enum, "runtime");
            Values<CaptainTierEnum>(schema.Defs["matcher"].Properties!["minimumTier"].Enum, "minimumTier");
            Values<AuthorityKindEnum>(schema.Defs["authority"].Properties!["kind"].Enum, "authority kind");
            Values<AuthorityScopeKindEnum>(schema.Defs["scope"].Properties!["kind"].Enum, "scope kind");
            Values<CaptainSelectionStrategyEnum>(schema.Defs["routing"].Properties!["selectionStrategy"].Enum, "selectionStrategy");
            Values<EmployeePriorityAvailabilityEnum>(schema.Defs["routing"].Properties!["priorityAvailability"].Enum, "priorityAvailability");
            Values<EmployeePriorityExhaustionEnum>(schema.Defs["routing"].Properties!["priorityExhaustion"].Enum, "priorityExhaustion");
            Values<StageOverrunActionEnum>(schema.Defs["routing"].Properties!["overrunAction"].Enum, "overrunAction");
            return Task.CompletedTask;
        }

        private static void Same(IReadOnlyList<string> fields, SchemaNode node, string where)
        {
            AssertEqual(String.Join(",", fields.OrderBy(f => f, StringComparer.Ordinal)), String.Join(",", node.Properties!.Keys.OrderBy(k => k, StringComparer.Ordinal)), "fields of " + where);
            AssertEqual(JsonValueKind.False, node.AdditionalProperties?.GetValueKind(), where + " takes no other fields");
        }

        private static void Values<T>(List<string>? values, string where) where T : struct, Enum
        {
            AssertEqual(String.Join(",", Enum.GetNames<T>()), String.Join(",", values ?? new List<string>()), "values of " + where);
        }

        private static Task ExamplesAsync()
        {
            string root = ApiSurfaceFiles.FindRepositoryRoot();
            string guide = (File.ReadAllText(Path.Combine(root, "docs", "ORG_MANIFESTS.md")) + File.ReadAllText(Path.Combine(root, "GETTING_STARTED.md"))).Replace("\r\n", "\n");
            List<string> texts = Regex.Matches(guide, "```yaml\n(.*?)```", RegexOptions.Singleline).Select(m => m.Groups[1].Value).ToList();
            AssertTrue(texts.Count >= 1, "the guide holds a manifest");
            texts.AddRange(Directory.GetFiles(Path.Combine(root, "examples", "organizations"), "*.yaml", SearchOption.AllDirectories).Select(File.ReadAllText));
            AssertTrue(texts.Count >= 2, "and the examples folder one");
            foreach (string text in texts)
            {
                ManifestDocument document = ManifestYamlReader.Read(text);
                AssertTrue(document.Valid, String.Join(" | ", document.Errors.Select(e => e.Line + ": " + e.Message)) + "\n" + text);
                AssertTrue(document.Manifest!.Employees.Count > 0, "employees");
            }

            return Task.CompletedTask;
        }

        private static async Task PersonAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestperson", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            AuthContext person = Person();
            Services services = new Services(db);
            await db.PromptTemplates.CreateAsync(new PromptTemplate("custom.base", "Base instructions.") { TenantId = Constants.DefaultTenantId }, ct);
            Employee lead = (await services.Employees.CreateAsync(person, new Employee("Lead", "custom.base") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Plan } }, null, ct)).Employee!;
            Employee other = (await services.Employees.CreateAsync(person, new Employee("Other Lead", "custom.base") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Plan } }, null, ct)).Employee!;
            Employee builder = (await services.Employees.CreateAsync(person, new Employee("Builder", "custom.base") { TenantId = Constants.DefaultTenantId, Title = "Old", ParentEmployeeId = lead.Id, Duties = new List<DutyEnum> { DutyEnum.Build } }, null, ct)).Employee!;
            await db.Captains.CreateAsync(new Captain("fast") { TenantId = Constants.DefaultTenantId, Runtime = AgentRuntimeEnum.ClaudeCode }, ct);

            string text = _Head + "employees:\n"
                + "  - name: Builder\n    title: New\n    manager: Other Lead\n    duties: [Build, Test]\n"
                + "  - name: Reviewer\n    manager: Lead\n    duties: [Judge]\n    instructions: |\n      Review it.\n"
                + "    routing:\n      defaultCaptain: fast\n      captainPriorities:\n        - captain: missing-one\n"
                + "    authority:\n      - kind: Dispatch\n        scopes:\n          - kind: Subtree\n            value: Lead\n        reason: follow-ups\n";
            ManifestPlan plan = await services.Manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = text }, ct);
            AssertTrue(plan.Valid, String.Join(" | ", plan.Errors.Select(e => e.Message)));
            AssertEqual("CreateTemplate,Create,Change,Move", String.Join(",", plan.Steps.Select(s => s.Kind)));
            AssertEqual(8, plan.Steps.Single(s => s.Kind == ManifestStepKindEnum.Create).Line, "the line of the entry");
            AssertEqual("Captain,Authority", String.Join(",", plan.Checklist.Select(c => c.Kind)), "captains first");
            AssertContains("armada authority grant \"Reviewer\" Dispatch --scope Subtree=Lead", plan.Checklist[1].Command ?? "");
            AssertFalse(plan.WidensAuthority, "nothing is granted without GrantAuthority");
            AssertEqual(0, (await db.ManifestApplies.EnumeratePageAsync(new EnumerationQuery(), Constants.DefaultTenantId, ct)).Objects.Count, "a preview writes nothing");

            ManifestApply apply = await services.Manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = text, Reason = "new team" }, ct);
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            Employee changed = (await db.Employees.ReadAsync(builder.Id, ct))!;
            AssertEqual("New", changed.Title);
            AssertEqual(other.Id, changed.ParentEmployeeId);
            EmployeeRevision revision = (await db.EmployeeRevisions.ReadAsync(Constants.DefaultTenantId, changed.CurrentRevisionId!, ct))!;
            AssertEqual(EmployeeRevisionOriginEnum.Manifest, revision.Origin);
            AssertContains(apply.Id, String.Join(",", revision.Evidence));
            AssertContains("new team", revision.Reason ?? "");
            Employee reviewer = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Reviewer", ct))!;
            AssertEqual(lead.Id, reviewer.ParentEmployeeId);
            AssertEqual("custom.reviewer", reviewer.PromptTemplateName);
            AssertEqual(0, reviewer.CaptainPriorities.Count, "the missing captain is left out");
            AssertNotNull(reviewer.DefaultCaptainId, "the captain this Admiral has is set");
            AssertEqual(1, (await db.ManifestApplies.ReadAsync(Constants.DefaultTenantId, apply.Id, ct))!.Steps.Count(s => s.Kind == ManifestStepKindEnum.Create), "the apply is recorded");

            ManifestPlan again = await services.Manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = text }, ct);
            AssertEqual(0, again.Steps.Count, "applied twice is applied once: " + String.Join(" | ", again.Steps.Select(s => s.Kind + " " + String.Join(";", s.Changes.Select(c => c.Field)))));

            ManifestApply reverted = await services.Manifests.RevertAsync(person, apply.Id, new ManifestRevertRequest { Reason = "wrong team" }, ct);
            AssertEqual(ManifestApplyStatusEnum.Reverted, reverted.Status, String.Join(" | ", reverted.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            changed = (await db.Employees.ReadAsync(builder.Id, ct))!;
            AssertEqual("Old", changed.Title);
            AssertEqual(lead.Id, changed.ParentEmployeeId);
            AssertEqual("Build", String.Join(",", changed.Duties), "the definition is rolled back");
            AssertEqual(EmployeeStatusEnum.Retired, (await db.Employees.ReadAsync(reviewer.Id, ct))!.Status);
            await ThrowsAsync<InvalidOperationException>(() => services.Manifests.RevertAsync(person, apply.Id, null, ct), "reverted once");
            await ThrowsAsync<ManifestInvalidException>(() => services.Manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = _Head + "employees:\n  - nam: x\n" }, ct), "a broken file");
            await ThrowsAsync<PersonOnlyException>(() => services.Manifests.RevertAsync(new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CredentialKind = CredentialKindEnum.Personal }, apply.Id, null, ct), "a token reverts nothing");
        }

        private static async Task EarlierNamesAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestnames", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            LoggingModule logging = LocalLogging.Create();
            await new EmployeeSeedService(db, new EmployeeService(db, new OrganizationTreeService(db)), logging).SeedAsync(ct);
            Services services = new Services(db);
            ManifestApplyRequest request = new ManifestApplyRequest
            {
                Manifest = _Head + "employees:\n  - name: Tool Builder\n    manager: Ask Armada\n    duties: [Build]\n  - name: Worker\n    description: Builds the tools.\n"
            };
            ManifestApply apply = await services.Manifests.ApplyAsync(Person(), request, ct);
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            Employee ceo = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, BuiltInEmployeeNames.Ceo, ct))!;
            AssertEqual(ceo.Id, (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Tool Builder", ct))!.ParentEmployeeId, "Ask Armada is the CEO");
            AssertEqual("Builds the tools.", (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, BuiltInEmployeeNames.SoftwareEngineer, ct))!.Description, "Worker is the Software Engineer");
            AssertNull(await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Worker", ct), "and no second one was hired");
            AssertEqual(0, (await services.Manifests.PreviewAsync(Person(), request, ct)).Steps.Count, "applying it again changes nothing");
        }

        private static async Task RemoteLeftOutAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestremote", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            AuthContext person = Person();
            Services services = new Services(db);
            await db.PromptTemplates.CreateAsync(new PromptTemplate("custom.base", "Base instructions.") { TenantId = Constants.DefaultTenantId }, ct);
            Employee lead = (await services.Employees.CreateAsync(person, new Employee("Lead", "custom.base") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Plan } }, null, ct)).Employee!;
            await db.Employees.CreateAsync(new Employee("Outside Judge", "custom.base") { TenantId = Constants.DefaultTenantId, ParentEmployeeId = lead.Id, RuntimeKind = EmployeeRuntimeKindEnum.Remote, Duties = new List<DutyEnum> { DutyEnum.Judge } }, ct);

            ManifestExport export = await services.Manifests.ExportAsync(person, new ManifestExportRequest { RootEmployeeId = lead.Id }, ct);
            AssertContains("Lead", export.Text);
            AssertFalse(export.Text.Contains("Outside Judge", StringComparison.Ordinal), "not written");
            AssertEqual(1, export.EmployeeCount);
            AssertContains("Outside Judge is a remote employee", String.Join("|", export.Notes));
        }

        private static async Task SkillAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestskill", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            AuthContext person = Person();
            Services services = new Services(db);
            ManifestApplyRequest request = new ManifestApplyRequest { Manifest = _Head + "employees:\n  - name: Publisher\n    duties: [Release]\n    skills: [House style]\n" };
            ManifestApply first = await services.Manifests.ApplyAsync(person, request, ct);
            AssertEqual(ManifestApplyStatusEnum.Applied, first.Status, String.Join(" | ", first.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            AssertTrue(first.Checklist.Any(c => c.Kind == ManifestChecklistKindEnum.Skill && c.Text.Contains("House style", StringComparison.Ordinal)), "the checklist names the skill");
            Employee hired = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Publisher", ct))!;
            AssertFalse(String.IsNullOrEmpty(hired.PromptTemplateName), "it has a template");

            await db.Skills.CreateAsync(new Skill { TenantId = Constants.DefaultTenantId, Name = "House style", Description = "How we write.", Content = "Short sentences." }, ct);
            ManifestPlan second = await services.Manifests.PreviewAsync(person, request, ct);
            AssertEqual("SetSkills", String.Join(",", second.Steps.Select(s => s.Kind)), "the next apply attaches it");
            AssertFalse(second.Checklist.Any(c => c.Kind == ManifestChecklistKindEnum.Skill));
        }

        private static async Task RunAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestrun", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            Services services = new Services(db);
            RecordedRequests requests = new RecordedRequests();
            services.Manifests.Requests = requests;
            await db.PromptTemplates.CreateAsync(new PromptTemplate("custom.base", "Base instructions.") { TenantId = Constants.DefaultTenantId }, ct);
            Employee executive = (await services.Employees.CreateAsync(Person(), new Employee("Head", "custom.base") { TenantId = Constants.DefaultTenantId, HasOffice = true }, new EmployeeChangeNote(), new List<AuthorityItem>(), ct)).Employee!;
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = executive.Id, ConversationId = "cnv_test", CredentialKind = CredentialKindEnum.Session };
            string text = _Head + "employees:\n  - name: Helper\n    manager: Head\n    instructions: Help.\n  - name: Deputy\n    executive: true\n    instructions: Lead.\n";

            ManifestApply apply = await services.Manifests.ApplyAsync(run, new ManifestApplyRequest { Manifest = text, Reason = "grow" }, ct);
            AssertEqual(ManifestApplyStatusEnum.PartlyApplied, apply.Status);
            AssertTrue(apply.Steps.All(s => s.Outcome == ManifestStepOutcomeEnum.Requested), String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            AssertContains("Only a signed-in person creates an executive", apply.Steps.Single(s => s.Kind == ManifestStepKindEnum.Create && s.EmployeeName == "Deputy").Message ?? "");
            AssertEqual("prp_recorded", apply.ProposalId);
            AssertEqual(executive.Id, apply.EmployeeId);
            AssertEqual("Helper,Deputy", String.Join(",", requests.Filed.Single().Only), "one request for the employees whose steps wait");
            AssertEqual(ManifestChecklistKindEnum.Approval, apply.Checklist.Last().Kind);
            AssertNull(await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Helper", ct), "nothing was hired");
            await ThrowsAsync<UnauthorizedAccessException>(() => services.Manifests.ApplyAsync(new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, MissionId = "msn_x", EmployeeId = executive.Id }, new ManifestApplyRequest { Manifest = text }, ct), "a mission applies nothing");
        }

        private static async Task ExecutiveAsksFirstAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifestexecutive", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            Services services = new Services(db);
            AuthContext caller = Person();
            caller.CredentialClient = CredentialClientEnum.Cli;
            ManifestApplyRequest request = new ManifestApplyRequest { Manifest = _Head + "employees:\n  - name: Product\n    executive: true\n    instructions: Lead.\n  - name: Builder\n    manager: Product\n    instructions: Build.\n" };

            await ThrowsAsync<PersonOnlyException>(() => services.Manifests.ApplyAsync(caller, request, ct), "no elevation");
            AssertEqual(0L, (await services.Manifests.EnumerateAsync(caller, new EnumerationQuery(), ct)).TotalRecords, "nothing was recorded");
            AssertNull(await db.PromptTemplates.ReadByNameAsync(Constants.DefaultTenantId, "custom.product", ct), "no template was written");

            caller.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(5);
            ManifestApply apply = await services.Manifests.ApplyAsync(caller, request, ct);
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            Employee builder = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Builder", ct))!;
            AssertEqual((await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Product", ct))!.Id, builder.ParentEmployeeId);
        }

        private static async Task WorkAsync(CancellationToken ct)
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            WakeRig rig = new WakeRig(fx);
            AuthorityService authority = new AuthorityService(fx.Db);
            OrganizationManifestService manifests = new OrganizationManifestService(fx.Db, new EmployeeService(fx.Db, new OrganizationTreeService(fx.Db)), new AuthorityGrantService(fx.Db, authority), authority) { StandingOrders = rig.Orders };
            AuthContext person = fx.Admin;
            string name = fx.Director.Name;
            string text = _Head + "employees:\n  - name: " + JsonSerializer.Serialize(name) + "\n    standingOrders:\n      - title: Main\n        objective: Keep main green\n        minIntervalMinutes: 30\n"
                + "    envelope:\n      - duty: Build\n        tier: Standard\n        maxFiles: 4\n";
            ManifestApply apply = await manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = text }, ct);
            AssertEqual("SetStandingOrder Applied,SetEnvelope Applied", String.Join(",", apply.Steps.Select(s => s.Kind + " " + s.Outcome)), String.Join(" | ", apply.Steps.Select(s => s.Message)));
            StandingOrder order = (await rig.ReadAsync(new StandingOrder { Id = apply.Steps[0].Inverse!.ItemId! }));
            AssertEqual(StandingOrderStateEnum.Active, order.State);
            AssertEqual(30, order.Definition.MinIntervalMinutes);
            AssertEqual(4, (await fx.Db.EmployeeEnvelopes.EnumerateByEmployeeAsync(fx.Director.TenantId!, fx.Director.Id, ct)).Single().MaxFiles);
            AssertEqual(0, (await manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = text }, ct)).Steps.Count, "applied twice is applied once");

            ManifestExport export = await manifests.ExportAsync(person, new ManifestExportRequest { RootEmployeeId = fx.Director.Id }, ct);
            ManifestEmployee written = ManifestYamlReader.Read(export.Text).Manifest!.Employees.Single(e => e.Name == name);
            AssertEqual("Keep main green", written.StandingOrders.Single().Objective);
            AssertEqual("Build Standard 4", written.Envelopes.Single().Duty + " " + written.Envelopes.Single().Tier + " " + written.Envelopes.Single().MaxFiles);
            AssertEqual(0, (await manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = export.Text }, ct)).Steps.Count(s => s.Kind == ManifestStepKindEnum.SetStandingOrder || s.Kind == ManifestStepKindEnum.SetEnvelope), "an export applies to nothing");

            // An order that dispatches says who does the work, by name.
            Vessel images = await fx.Db.Vessels.CreateAsync(new Vessel("images", "https://example.invalid/images.git") { TenantId = fx.Director.TenantId, UserId = person.UserId }, ct);
            string dispatches = _Head + "employees:\n  - name: " + JsonSerializer.Serialize(name) + "\n    standingOrders:\n      - title: Images\n        objective: Build the image\n        action: Dispatch\n        vessel: images\n        workEmployee: "
                + JsonSerializer.Serialize(fx.Builder.Name) + "\n        workDuty: General\n";
            ManifestApply third = await manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = dispatches }, ct);
            AssertEqual("SetStandingOrder Applied", String.Join(",", third.Steps.Select(s => s.Kind + " " + s.Outcome)), String.Join(" | ", third.Steps.Select(s => s.Message)));
            StandingOrder imageOrder = await rig.ReadAsync(new StandingOrder { Id = third.Steps[0].Inverse!.ItemId! });
            AssertEqual(fx.Builder.Id, imageOrder.Definition.WorkEmployeeId);
            AssertEqual(DutyEnum.General, imageOrder.Definition.WorkDuty);
            AssertEqual(images.Id, imageOrder.Definition.VesselId);
            ManifestExport worked = await manifests.ExportAsync(person, new ManifestExportRequest { RootEmployeeId = fx.Director.Id }, ct);
            ManifestStandingOrder exported = ManifestYamlReader.Read(worked.Text).Manifest!.Employees.Single(e => e.Name == name).StandingOrders.Single(o => o.Title == "Images");
            AssertEqual(fx.Builder.Name + " General", exported.WorkEmployee + " " + exported.WorkDuty);
            AssertEqual(0, (await manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = dispatches }, ct)).Steps.Count, "applied twice is applied once");

            string more = text.Replace("minIntervalMinutes: 30", "healthy: The build passed", StringComparison.Ordinal).Replace("maxFiles: 4", "maxSteps: 9", StringComparison.Ordinal);
            ManifestApply second = await manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = more }, ct);
            order = await rig.ReadAsync(order);
            AssertEqual("The build passed", order.Definition.Healthy);
            AssertEqual(30, order.Definition.MinIntervalMinutes, "a field left out stays");
            AssertEqual("4,9", String.Join(",", (await fx.Db.EmployeeEnvelopes.EnumerateByEmployeeAsync(fx.Director.TenantId!, fx.Director.Id, ct)).Select(e => e.MaxFiles + "," + e.MaxSteps)));

            AuthContext run = fx.RunOf(fx.Vp);
            ManifestApply asked = await manifests.ApplyAsync(run, new ManifestApplyRequest { Manifest = text.Replace("Keep main green", "Delete main", StringComparison.Ordinal).Replace("maxFiles: 4", "maxFiles: 5", StringComparison.Ordinal) }, ct);
            AssertTrue(asked.Steps.Count == 2 && asked.Steps.All(s => s.Outcome == ManifestStepOutcomeEnum.Requested), String.Join(" | ", asked.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));

            ManifestApply undone = await manifests.RevertAsync(person, second.Id, null, ct);
            AssertEqual(ManifestApplyStatusEnum.Reverted, undone.Status, String.Join(" | ", undone.Steps.Select(s => s.Message)));
            AssertNull((await rig.ReadAsync(order)).Definition.Healthy);
            AssertNull((await fx.Db.EmployeeEnvelopes.EnumerateByEmployeeAsync(fx.Director.TenantId!, fx.Director.Id, ct)).Single().MaxSteps);
            await manifests.RevertAsync(person, apply.Id, null, ct);
            AssertEqual(StandingOrderStateEnum.Paused, (await rig.ReadAsync(order)).State, "an order the apply set is paused");
            AssertEqual(0, (await fx.Db.EmployeeEnvelopes.EnumerateByEmployeeAsync(fx.Director.TenantId!, fx.Director.Id, ct)).Count);
        }

        private static async Task TemplateAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("manifesttemplate", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            AuthContext person = Person();
            Services services = new Services(db);
            EmployeeTemplate template = (await Armada.Core.Services.Hiring.EmployeeTemplateService.FindAsync(db, Constants.DefaultTenantId, "etp_builtin_test", ct))!;
            string text = _Head + "employees:\n  - name: Template Hire\n    template: " + template.Name + "\n";
            ManifestPlan plan = await services.Manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = text }, ct);
            AssertTrue(plan.Valid, String.Join(" | ", plan.Errors.Select(e => e.Message)));
            ManifestApply apply = await services.Manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = text }, ct);
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            Employee hired = (await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Template Hire", ct))!;
            AssertEqual(template.Title, hired.Title, "the template's title");
            AssertEqual(String.Join(",", template.Duties), String.Join(",", hired.Duties), "the template's duties");

            ManifestPlan missing = await services.Manifests.PreviewAsync(person, new ManifestApplyRequest { Manifest = _Head + "employees:\n  - name: Nobody\n    template: no-such-template\n" }, ct);
            AssertFalse(missing.Valid, "an unknown template is refused");
            AssertContains("no-such-template", String.Join(" | ", missing.Errors.Select(e => e.Message)));
        }

        private static async Task AdviceAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("orgadvice", token: ct);
            using DatabaseDriver db = await OpenAsync(isolated, ct);
            Services services = new Services(db);
            AuthContext person = Person();
            await db.PromptTemplates.CreateAsync(new PromptTemplate("custom.base", "Base instructions.") { TenantId = Constants.DefaultTenantId }, ct);
            Employee head = (await services.Employees.CreateAsync(person, new Employee("Head", "custom.base") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Plan } }, null, ct)).Employee!;
            Employee twin = (await services.Employees.CreateAsync(person, new Employee("Twin", "custom.base") { TenantId = Constants.DefaultTenantId, ParentEmployeeId = head.Id, Duties = new List<DutyEnum> { DutyEnum.Build } }, null, ct)).Employee!;
            Employee copy = (await services.Employees.CreateAsync(person, new Employee("Twin Copy", "custom.base") { TenantId = Constants.DefaultTenantId, ParentEmployeeId = head.Id, Duties = new List<DutyEnum> { DutyEnum.Build } }, null, ct)).Employee!;
            Employee old = await db.Employees.CreateAsync(new Employee("Old Hand", "custom.base") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Test }, CreatedUtc = DateTime.UtcNow.AddDays(-60) }, ct);
            await db.Captains.CreateAsync(new Captain("builders-only") { TenantId = Constants.DefaultTenantId, Runtime = AgentRuntimeEnum.ClaudeCode, AllowedDuties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Plan } }, ct);

            OrganizationAdviceService advice = new OrganizationAdviceService(db);
            advice.Register(new FixedSource(new OrganizationAdvice { Kind = OrganizationAdviceKindEnum.AtSpanLimit, EmployeeId = head.Id, EmployeeName = head.Name, Message = "at limit", Suggestion = "hire a lead" }));
            List<OrganizationAdvice> all = (await advice.ReadAsync(person, new OrganizationAdviceQuery(), ct)).Objects;
            string seen = String.Join(" | ", all.Select(a => a.Kind + " " + a.EmployeeName));
            AssertTrue(all.Any(a => a.Kind == OrganizationAdviceKindEnum.Idle && a.EmployeeId == old.Id), "idle: " + seen);
            AssertFalse(all.Any(a => a.Kind == OrganizationAdviceKindEnum.Idle && a.EmployeeId == twin.Id), "a new employee is not idle: " + seen);
            OrganizationAdvice duplicate = all.Single(a => a.Kind == OrganizationAdviceKindEnum.DuplicateDefinition);
            AssertEqual(copy.Id, duplicate.EmployeeId);
            AssertEqual(twin.Id, duplicate.RelatedEmployeeId);
            AssertTrue(all.Any(a => a.Kind == OrganizationAdviceKindEnum.NoCaptain && a.EmployeeId == old.Id), "no captain may test: " + seen);
            AssertFalse(all.Any(a => a.Kind == OrganizationAdviceKindEnum.NoCaptain && a.EmployeeId == twin.Id), "a builder is served: " + seen);
            AssertTrue(all.Any(a => a.Kind == OrganizationAdviceKindEnum.AtSpanLimit), "a registered source adds its advice");

            AssertEqual("Idle", String.Join(",", (await advice.ReadAsync(person, new OrganizationAdviceQuery { Kind = OrganizationAdviceKindEnum.Idle }, ct)).Objects.Select(a => a.Kind).Distinct()));
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = head.Id, ConversationId = "cnv_test", CredentialKind = CredentialKindEnum.Session };
            List<OrganizationAdvice> mine = (await advice.ReadAsync(run, new OrganizationAdviceQuery(), ct)).Objects;
            AssertFalse(mine.Any(a => a.EmployeeId == old.Id), "a run sees its subtree only");
            AssertTrue(mine.Any(a => a.EmployeeId == copy.Id), "and what is in it");

            // The real sources: the Span guard (head has two reports) and the card lint (no description, no skills).
            OrganizationAdviceService sourced = SpanLimitAdvice.Registered(AgentCardLintAdvice.Registered(new OrganizationAdviceService(db), new AgentCardService(db)),
                new ArmadaSettings { Guards = new GuardSettings { Span = new GuardLimitSettings(2) } });
            List<OrganizationAdvice> real = (await sourced.ReadAsync(person, new OrganizationAdviceQuery(), ct)).Objects;
            seen = String.Join(" | ", real.Select(a => a.Kind + " " + a.EmployeeName));
            AssertEqual(head.Id, real.Single(a => a.Kind == OrganizationAdviceKindEnum.AtSpanLimit).EmployeeId, "at the span limit: " + seen);
            AssertTrue(real.Any(a => a.Kind == OrganizationAdviceKindEnum.CardLint && a.EmployeeId == twin.Id), "card lint: " + seen);
            OrganizationAdviceService wide = SpanLimitAdvice.Registered(new OrganizationAdviceService(db), new ArmadaSettings());
            AssertFalse((await wide.ReadAsync(person, new OrganizationAdviceQuery(), ct)).Objects.Any(a => a.Kind == OrganizationAdviceKindEnum.AtSpanLimit), "under the default limit");
        }

        private static async Task<DatabaseDriver> OpenAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            LoggingModule logging = LocalLogging.Create();
            DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging);
            await db.InitializeAsync(ct);
            return db;
        }

        private static AuthContext Person()
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, CredentialClient = CredentialClientEnum.Dashboard };
        }

        private static async Task ThrowsAsync<T>(Func<Task> call, string what) where T : Exception
        {
            try
            {
                await call();
            }
            catch (T)
            {
                return;
            }

            AssertTrue(false, what + ": expected " + typeof(T).Name);
        }

        private sealed class Services
        {
            internal EmployeeService Employees { get; }

            internal OrganizationManifestService Manifests { get; }

            internal Services(DatabaseDriver db)
            {
                Employees = new EmployeeService(db, new OrganizationTreeService(db));
                AuthorityService authority = new AuthorityService(db);
                Manifests = new OrganizationManifestService(db, Employees, new AuthorityGrantService(db, authority), authority);
            }
        }

        private sealed class RecordedRequests : IManifestRequests
        {
            internal List<ManifestApplyRequest> Filed { get; } = new List<ManifestApplyRequest>();

            public Task<string?> FileAsync(AuthContext caller, ManifestApplyRequest request, string summary, CancellationToken token = default)
            {
                Filed.Add(request);
                return Task.FromResult<string?>("prp_recorded");
            }
        }

        private sealed class FixedSource : IOrganizationAdviceSource
        {
            private readonly OrganizationAdvice _Advice;

            internal FixedSource(OrganizationAdvice advice)
            {
                _Advice = advice;
            }

            public Task<List<OrganizationAdvice>> ReadAsync(string tenantId, IReadOnlyList<Employee> employees, CancellationToken token = default)
            {
                return Task.FromResult(new List<OrganizationAdvice> { _Advice });
            }
        }

        private sealed class SchemaNode
        {
            [System.Text.Json.Serialization.JsonPropertyName("const")]
            public string? Const { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("enum")]
            public List<string>? Enum { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("properties")]
            public Dictionary<string, SchemaNode>? Properties { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("items")]
            public SchemaNode? Items { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("additionalProperties")]
            public System.Text.Json.Nodes.JsonNode? AdditionalProperties { get; set; }

            [System.Text.Json.Serialization.JsonPropertyName("$defs")]
            public Dictionary<string, SchemaNode>? Defs { get; set; }
        }
    }
}
