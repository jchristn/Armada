namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The edges of the security review, documentation, research and triage duties that
    /// <see cref="SecurityAndDocumentDutiesSuite"/> leaves out: what the submit tool refuses, how the values are read, retired
    /// employees, employees that may not be chosen, and edited templates.
    /// </summary>
    public sealed class SecurityAndDocumentEdgesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecurityAndDocumentEdges";
        private const string _Tenant = EmployeeFixture.TenantA;
        private static readonly string[] _SecurityHeadings = { "Findings", "Exploit Paths", "Recommended Fixes", "Residual Risks" };
        private static readonly string[] _RecordDirectives = { "create_memory", "update_vessel_context" };
        private static readonly string[] _DocumentHeadings = { "Documents Changed", "Accuracy Checks", "Residual Gaps" };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Security reviews, documentation, research and triage: edges", new List<TestCaseDescriptor>
            {
                Case("duty_values_and_json", "SecurityReview and Document are read and written by name; omitted and null mean none, an empty, blank or unknown value is refused, and a captain's list without them keeps the captain from the work", TestTags.Negative, JsonAsync),
                Case("submission_sections", "The submit tool refuses a security review or documentation result that lacks any one section, or has it blank, stores nothing, and takes the complete one", TestTags.Negative, SectionsAsync),
                Case("submission_kinds", "A security review and a documentation stage can submit neither a verdict nor a blocked result", TestTags.Negative, KindsAsync),
                Case("retired_stays_retired", "A retired built-in employee is neither replaced nor changed by later starts, and its duty finds nobody", TestTags.Negative, RetiredAsync),
                Case("only_who_may_be_chosen", "An own Research or Triage employee that is private, retired or of another tenant is not chosen, one below the executive that dispatches is, and of two shared ones the built-in is neither", TestTags.Negative, ChoiceAsync),
                Case("edited_templates_stay", "An edited template of each new employee survives later starts, and a Document stage reads the edited documentation template", TestTags.Positive, TemplatesAsync),
                Case("variants_keep_duties_apart", "Lean and Compact prompts, and a profile that replaces the template, keep the two duties of the Technical Writer apart", TestTags.Negative, VariantsAsync),
                Case("instructions_in_every_variant", "The whole instructions of a Document stage, for a Current, Lean or Compact captain, show pinned notes and tell of no recording, while those of a Record stage do", TestTags.Negative, InstructionVariantsAsync),
                Case("edited_context_updates", "A person's own model context update text reaches a Record stage and no Document stage, and with model context off neither", TestTags.Negative, EditedContextUpdatesAsync),
                Case("notes_that_do_not_fit", "Pinned notes past the cap are counted the same with and without the request to write notes, which is made unless left out", TestTags.Negative, NotesThatDoNotFitAsync)
            });
        }

        private static Task JsonAsync(EmployeeFixture fx)
        {
            foreach (DutyEnum duty in new[] { DutyEnum.SecurityReview, DutyEnum.Document })
            {
                AssertEqual("\"" + duty + "\"", JsonSerializer.Serialize(duty));
                AssertEqual(duty, JsonSerializer.Deserialize<Mission>("{\"Title\":\"t\",\"Duty\":\"" + duty + "\"}")!.Duty);
                AssertEqual(duty, JsonSerializer.Deserialize<MissionDescription>("{\"Title\":\"t\",\"Duty\":\"" + duty + "\"}")!.Duty);
                foreach (string open in new[] { "{\"Name\":\"c\"}", "{\"Name\":\"c\",\"AllowedDuties\":null}", "{\"Name\":\"c\",\"AllowedDuties\":[]}", "{\"Name\":\"c\",\"AllowedDuties\":[\"" + duty + "\"]}" })
                    AssertTrue(DutyResolver.Allows(JsonSerializer.Deserialize<Captain>(open)!, duty), open);
                AssertFalse(DutyResolver.Allows(JsonSerializer.Deserialize<Captain>("{\"Name\":\"c\",\"AllowedDuties\":[\"Build\",\"Judge\",\"Record\"]}")!, duty), "Judge does not include reviews of security, nor Record documentation");
            }

            foreach (string none in new[] { "{\"Title\":\"t\"}", "{\"Title\":\"t\",\"Duty\":null}" })
                AssertNull(JsonSerializer.Deserialize<MissionDescription>(none)!.Duty, none);
            foreach (string wrong in new[] { "", "   ", "Security", "Documentation" })
                AssertThrows<JsonException>(() => JsonSerializer.Deserialize<MissionDescription>("{\"Title\":\"t\",\"Duty\":\"" + wrong + "\"}"), "'" + wrong + "' is no duty");
            return Task.CompletedTask;
        }

        private static async Task SectionsAsync(EmployeeFixture fx)
        {
            StageSubmissionService service = new StageSubmissionService(fx.Db, LocalLogging.Create());
            foreach (DutyEnum duty in new[] { DutyEnum.SecurityReview, DutyEnum.Document })
            {
                string[] headings = duty == DutyEnum.Document ? _DocumentHeadings : _SecurityHeadings;
                Mission mission = await RunningAsync(fx, duty);
                foreach (string left in headings)
                    foreach (string? body in new[] { null, "", "   " })
                    {
                        StageSubmitResult refused = await service.SubmitAsync(mission, StageSubmissionKindEnum.Result, ResultJson("complete", headings, left, body), StageSubmissionSourceEnum.Mcp);
                        AssertFalse(refused.Accepted, duty + " without " + left);
                        AssertContains("\"" + left + "\"", String.Join("; ", refused.Errors), "the error names the section");
                    }

                AssertEqual(0, (await fx.Db.StageSubmissions.EnumerateByMissionAsync(mission.Id)).Count, "a refused result is not stored");
                StageSubmitResult accepted = await service.SubmitAsync(mission, StageSubmissionKindEnum.Result, ResultJson("complete", headings, null, null), StageSubmissionSourceEnum.Mcp);
                AssertTrue(accepted.Accepted, String.Join("; ", accepted.Errors));
                AssertEqual(1, (await fx.Db.StageSubmissions.EnumerateByMissionAsync(mission.Id)).Count);
            }
        }

        private static async Task KindsAsync(EmployeeFixture fx)
        {
            StageSubmissionService service = new StageSubmissionService(fx.Db, LocalLogging.Create());
            foreach (DutyEnum duty in new[] { DutyEnum.SecurityReview, DutyEnum.Document })
            {
                Mission mission = await RunningAsync(fx, duty);
                StageSubmitResult verdict = await service.SubmitAsync(mission, StageSubmissionKindEnum.Verdict, "{\"verdict\":\"FAIL\"}", StageSubmissionSourceEnum.Mcp);
                AssertFalse(verdict.Accepted, duty + " gives no verdict");
                AssertContains("armada_submit_result", String.Join("; ", verdict.Errors), "it is told which tool is its own");
                StageSubmitResult blocked = await service.SubmitAsync(mission, StageSubmissionKindEnum.Result, ResultJson("blocked", duty == DutyEnum.Document ? _DocumentHeadings : _SecurityHeadings, null, null), StageSubmissionSourceEnum.Mcp);
                AssertFalse(blocked.Accepted, duty + " sends no work back");
                AssertContains("blocked", String.Join("; ", blocked.Errors));
            }
        }

        private static async Task RetiredAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            string[] names = { "Security Engineer", "Researcher", "Triager", "Technical Writer" };
            await DutiesAsync(fx, "Technical Writer", DutyEnum.Record);
            foreach (string name in names)
                AssertTrue(await fx.Db.Employees.RetireAsync(await NamedAsync(fx, name), null, null), name);
            int count = (await AllAsync(fx)).Count;
            for (int start = 0; start < 2; start++) AssertEqual(0, await SeedAsync(fx), "start " + start);

            List<Employee> after = await AllAsync(fx);
            AssertEqual(count, after.Count, "nobody is added");
            foreach (string name in names)
                AssertEqual(EmployeeStatusEnum.Retired, after.Single(e => e.Name == name).Status, name);
            AssertEqual("Record", String.Join(",", after.Single(e => e.Name == "Technical Writer").Duties), "a retired one gets no duty");
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
                AssertEqual(duty, (await RefusedAsync(fx, duty)).Duty);
        }

        private static async Task ChoiceAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            Employee ceo = await NamedAsync(fx, "CEO");
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
            {
                Employee builtIn = await NamedAsync(fx, CompanyStructure.ForDuty(duty)!.Name);
                Employee other = await fx.HireAsync(fx.AdminB, "Theirs " + duty);
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminB, other.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { duty }, Shared = true }));
                Employee own = await fx.HireAsync(fx.AdminA, "Private " + duty);
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, own.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { duty }, Shared = false }));
                AssertEqual(builtIn.Id, (await ResolveAsync(fx, duty, null)).Employee?.Id, "a private employee, or one of another tenant, was never found by its duty");

                Employee below = await fx.HireAsync(fx.AdminA, "Below " + duty, ceo);
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, below.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { duty }, Shared = false }));
                AssertEqual(below.Id, (await ResolveAsync(fx, duty, ceo.Id)).Employee?.Id, "the CEO's own report does it, though it is not shared");

                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, own.Id, new EmployeeUpdateRequest { Shared = true }));
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, below.Id, new EmployeeUpdateRequest { Shared = true }));
                string? chosen = (await ResolveAsync(fx, duty, null)).Employee?.Id;
                AssertTrue(chosen == own.Id || chosen == below.Id, "one of the two shared ones, not the built-in");
                foreach (Employee gone in new[] { own, below })
                    await OkAsync(fx.Employees.RetireAsync(fx.AdminA, gone.Id));
                AssertEqual(builtIn.Id, (await ResolveAsync(fx, duty, null)).Employee?.Id, "retired ones leave it to the built-in");
            }
        }

        private static async Task TemplatesAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            string[] names = { DutyCatalog.SecurityReviewTemplateName, DutyCatalog.DocumentTemplateName, DutyCatalog.ResearchTemplateName, DutyCatalog.TriageTemplateName };
            AssertEqual(names.Length, names.Distinct(StringComparer.Ordinal).Count(), "each has its own");
            foreach (string name in names)
            {
                PromptTemplate stored = (await fx.Db.PromptTemplates.ReadByNameAsync(name))!;
                stored.Content = "OUR RULES for " + name;
                await fx.Db.PromptTemplates.UpdateAsync(stored);
            }

            for (int start = 0; start < 2; start++) await templates.SeedDefaultsAsync();
            foreach (string name in names)
                AssertEqual("OUR RULES for " + name, (await fx.Db.PromptTemplates.ReadByNameAsync(name))!.Content);
            Employee writer = await NamedAsync(fx, "Technical Writer");
            AssertContains("OUR RULES for " + DutyCatalog.DocumentTemplateName, await PromptAsync(templates, writer, DutyEnum.Document, PromptVariantEnum.Current));
            AssertFalse((await PromptAsync(templates, writer, DutyEnum.Record, PromptVariantEnum.Current)).Contains("OUR RULES", StringComparison.Ordinal), "a Record stage does not read it");
        }

        private static async Task VariantsAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            foreach (PromptVariantEnum variant in Enum.GetValues<PromptVariantEnum>())
            {
                string document = await PromptAsync(templates, writer, DutyEnum.Document, variant);
                AssertContains("technical writer agent", document, variant.ToString());
                foreach (string foreign in new[] { "create_memory", "distill", "Recorder" }) AssertFalse(document.Contains(foreign, StringComparison.OrdinalIgnoreCase), variant + " documentation reads '" + foreign + "'");
                string record = await PromptAsync(templates, writer, DutyEnum.Record, variant);
                AssertContains("memor", record, variant.ToString());
                AssertFalse(record.Contains("technical writer agent", StringComparison.Ordinal) || record.Contains("Residual Gaps", StringComparison.Ordinal), variant + " recording writes no documents");
            }

            // A profile can replace the template by name; for a duty that keeps apart, it belongs to the first duty.
            AssertTrue(DutyPrompts.AreFor(writer, DutyEnum.Record), "a profile's changes are for recording");
            AssertFalse(DutyPrompts.AreFor(writer, DutyEnum.Document), "and not for documentation");
        }

        private static async Task InstructionVariantsAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            Vessel vessel = await VesselAsync(fx, true);
            await PinAsync(fx, writer, "HOUSE-TERMS: say vessel.");
            HashSet<string> rendered = new HashSet<string>(StringComparer.Ordinal);
            foreach (PromptVariantEnum variant in Enum.GetValues<PromptVariantEnum>())
            {
                Captain captain = new Captain("writer-" + variant) { RuntimeOptionsJson = "{\"promptVariant\":\"" + variant + "\"}" };
                string document = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Document, captain);
                rendered.Add(document);
                AssertContains("technical writer agent", document, variant.ToString());
                AssertContains("HOUSE-TERMS", document, variant + " reads the pinned note");
                AssertContains("search_memory", document, variant + " may look things up");
                foreach (string directive in _RecordDirectives) AssertFalse(document.Contains(directive, StringComparison.Ordinal), variant + " documentation is told of " + directive);
                string record = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Record, captain);
                foreach (string directive in _RecordDirectives) AssertContains(directive, record, variant + " recording");
            }

            AssertEqual(Enum.GetValues<PromptVariantEnum>().Length, rendered.Count, "the captain's variant was used each time");
        }

        private static async Task EditedContextUpdatesAsync(EmployeeFixture fx)
        {
            await SeedAsync(fx);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            PromptTemplate stored = (await fx.Db.PromptTemplates.ReadByNameAsync("mission.model_context_updates"))!;
            stored.Content = "## House Log\nWRITE DOWN what you learned.\n";
            await fx.Db.PromptTemplates.UpdateAsync(stored);
            Employee writer = await NamedAsync(fx, "Technical Writer");
            Vessel on = await VesselAsync(fx, true);
            Vessel off = await VesselAsync(fx, false);
            AssertContains("WRITE DOWN what you learned", await InstructionsAsync(fx, templates, on, writer, DutyEnum.Record, null));
            AssertFalse((await InstructionsAsync(fx, templates, on, writer, DutyEnum.Document, null)).Contains("WRITE DOWN", StringComparison.Ordinal), "the edited text does not reach a Document stage");
            foreach (DutyEnum duty in new[] { DutyEnum.Record, DutyEnum.Document })
                AssertFalse((await InstructionsAsync(fx, templates, off, writer, duty, null)).Contains("WRITE DOWN", StringComparison.Ordinal), duty + " on a vessel with model context off");
        }

        private static Task NotesThatDoNotFitAsync(EmployeeFixture fx)
        {
            List<Memory> notes = new List<Memory>();
            foreach (string text in new[] { "SHORT", new string('x', 2000), new string('y', 2000) })
                notes.Add(new Memory { MemoryScope = MemoryScopeEnum.Employee, EmployeeId = "emp_writer", Content = text, Pinned = true });
            string told = EmployeeNotesSection.Render(notes, "emp_writer", 1000);
            string silent = EmployeeNotesSection.Render(notes, "emp_writer", 1000, asksForNotes: false);
            foreach (string section in new[] { told, silent })
            {
                AssertContains("SHORT", section);
                AssertContains("- 2 more pinned notes did not fit; get_memory reads one by id.", section);
            }

            AssertTrue(told.EndsWith(" Search it before you guess, and write what you learn with create_memory.", StringComparison.Ordinal), told);
            AssertEqual(told.Replace(", and write what you learn with create_memory.", ".", StringComparison.Ordinal), silent, "nothing else differs");
            AssertEqual("", EmployeeNotesSection.Render(notes, "emp_writer", 1, asksForNotes: false), "no note fits");
            AssertEqual("", EmployeeNotesSection.Render(new List<Memory>(), "emp_writer", 1000, asksForNotes: false), "no note");
            return Task.CompletedTask;
        }

        private static Task<Vessel> VesselAsync(EmployeeFixture fx, bool modelContext)
        {
            return fx.Db.Vessels.CreateAsync(new Vessel("docs-context-" + modelContext, "https://example.invalid/docs.git") { TenantId = _Tenant, EnableModelContext = modelContext });
        }

        private static Task PinAsync(EmployeeFixture fx, Employee employee, string content)
        {
            return new EmployeeMemoryService(fx.Db, new ArmadaSettings().Memory, LocalLogging.Create()).CreateAsync(fx.AdminA, employee.Id,
                new MemoryNoteRequest { MemoryScope = MemoryScopeEnum.Employee, Content = content, Pinned = true });
        }

        // The whole CLAUDE.md that a captain gets for the stage.
        private static async Task<string> InstructionsAsync(EmployeeFixture fx, PromptTemplateService templates, Vessel vessel, Employee employee, DutyEnum duty, Captain? captain)
        {
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission(duty + " work", "Do it.")
            {
                TenantId = _Tenant, VesselId = vessel.Id, EmployeeId = employee.Id, EmployeeName = employee.Name, Duty = duty
            });
            StubGitService git = new StubGitService();
            ArmadaSettings settings = new ArmadaSettings();
            DockService docks = new DockService(LocalLogging.Create(), fx.Db, settings, git);
            MissionService missions = new MissionService(LocalLogging.Create(), fx.Db, settings, docks, new CaptainService(LocalLogging.Create(), fx.Db, settings, git, docks), templates, git);
            string directory = TestTemp.NewDirectory("duty-edges");
            try
            {
                await missions.GenerateClaudeMdAsync(directory, mission, vessel, captain);
                return await File.ReadAllTextAsync(Path.Combine(directory, "CLAUDE.md"));
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        // What MissionInstructionWriter renders for the employee: the template its duty takes, in the variant of the captain.
        private static Task<string> PromptAsync(PromptTemplateService templates, Employee employee, DutyEnum duty, PromptVariantEnum variant)
        {
            return MissionPromptBuilder.ResolveEmployeePromptAsync(duty, employee.Name, DutyPrompts.TemplateFor(employee, duty), variant, new Dictionary<string, string>(), templates);
        }

        private static Task<Mission> RunningAsync(EmployeeFixture fx, DutyEnum duty)
        {
            return fx.Db.Missions.CreateAsync(new Mission(duty + " work", "Do it.") { TenantId = _Tenant, Duty = duty, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow });
        }

        // A result with every heading; the one in without is left out, or has the body given.
        private static string ResultJson(string status, string[] headings, string? without, string? body)
        {
            return "{\"status\":\"" + status + "\",\"summary\":\"Read the sign-in code.\",\"sections\":["
                + String.Join(",", headings.Where(h => h != without || body != null).Select(h => "{\"heading\":\"" + h + "\",\"body\":\"" + (h == without ? body : "Checked src/a.cs against the guide.") + "\"}"))
                + "],\"evidence\":{\"checksRun\":[],\"inspectedFiles\":[\"src/a.cs\"]}}";
        }

        private static Task<StageEmployeeResolution> ResolveAsync(EmployeeFixture fx, DutyEnum duty, string? dispatcherId)
        {
            return new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.UserA.UserId, Duty = duty, DispatchingEmployeeId = dispatcherId });
        }

        private static async Task<NoEmployeeForDutyException> RefusedAsync(EmployeeFixture fx, DutyEnum duty)
        {
            try
            {
                StageEmployeeResolution found = await ResolveAsync(fx, duty, null);
                throw new AssertionException(duty + " went to " + (found.Employee?.Name ?? "nobody") + " instead of being refused");
            }
            catch (NoEmployeeForDutyException ex)
            {
                return ex;
            }
        }

        private static Task<int> SeedAsync(EmployeeFixture fx)
        {
            return new EmployeeSeedService(fx.Db, fx.Employees, LocalLogging.Create()).SeedTenantAsync(_Tenant);
        }

        private static Task<List<Employee>> AllAsync(EmployeeFixture fx)
        {
            return fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(_Tenant));
        }

        private static async Task<Employee> NamedAsync(EmployeeFixture fx, string name)
        {
            return await fx.Db.Employees.ReadByNameAsync(_Tenant, name) ?? throw new InvalidOperationException("No employee named " + name);
        }

        private static async Task DutiesAsync(EmployeeFixture fx, string name, params DutyEnum[] duties)
        {
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, name)).Id, new EmployeeUpdateRequest { Duties = duties.ToList() }));
        }

        private static async Task OkAsync(Task<EmployeeWriteResult> write)
        {
            EmployeeWriteResult result = await write;
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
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
