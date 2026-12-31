namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The built-in Security Engineer, Researcher and Triager and the second duty of the Technical Writer: who gets them on an
    /// existing installation, who does the work, and which instructions each duty gets.
    /// </summary>
    public sealed class SecurityAndDocumentDutiesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecurityAndDocumentDuties";
        private const string _Tenant = EmployeeFixture.TenantA;
        private const string _RecordText = "Record a few durable facts";
        private const string _DocumentText = "You are an Armada technical writer agent";
        private static readonly DutyEnum[] _NewRoles = { DutyEnum.SecurityReview, DutyEnum.Research, DutyEnum.Triage };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("existing_company_gets_them_once", "A tenant whose company structure is older gets the three employees and the Technical Writer its duty once, and nothing else changes", TestTags.Positive, JoinsAsync),
                Case("starts_at_the_same_time", "Upgrade starts at the same time add each employee and the duty once", TestTags.Reliability, ConcurrentAsync),
                Case("removed_stays_removed", "A duty a person took away is not given back, and no second employee is made for it, over repeated starts", TestTags.Negative, RemovedAsync),
                Case("customized_stays", "A Technical Writer with a person's description, instructions and further duties keeps them and gets the duty last", TestTags.Negative, CustomizedAsync),
                Case("own_names_stay", "Employees of the tenant that have the new names keep them, their duties and their work", TestTags.Negative, OwnNamesAsync),
                Case("flat_tenant", "A tenant that kept the flat organization gets no new employee before it reorganizes; its Recorder gets the duty once and still records", TestTags.Positive, FlatAsync),
                Case("built_in_does_research_and_triage", "Research and Triage without an employee go to the built-in ones; without anybody the refusal stays", TestTags.Positive, BuiltInAsync),
                Case("own_employee_keeps_its_work", "A tenant's own Research or Triage employee gets the same missions and stages after the upgrade as before it", TestTags.Negative, OwnKeepsAsync),
                Case("built_in_given_the_duty_keeps_it", "A built-in employee that a person gave Research keeps that work, and the Researcher is added all the same", TestTags.Negative, OtherBuiltInAsync),
                Case("writer_without_a_duty", "Naming the Technical Writer without a duty means Document for a mission, and Record for the name Recorder, a stage or a mission that has it", TestTags.Positive, WriterDutyAsync),
                Case("recorded_pipelines_unchanged", "The Recorded and FullPipeline pipelines still end with a Record stage of the Technical Writer", TestTags.Positive, PipelinesAsync),
                Case("prompt_follows_the_duty", "A Document stage gets the documentation instructions and no word of recording, a Record stage the reverse, with shipped, own and profile instructions", TestTags.Positive, PromptAsync),
                Case("document_with_model_context", "A Document stage reads enabled vessel context without being told to record new memory, while Record keeps its instructions", TestTags.Negative, DocumentWithModelContextAsync),
                Case("document_with_pinned_notes", "A Document stage reads its pinned notes without being told to write new ones, while Record and Build keep that line", TestTags.Negative, DocumentWithPinnedNotesAsync),
                Case("triager_reported_by_contract", "VP Product, the company role and the template describe the Triager by the fields of the triage contract", TestTags.Positive, TriagerWordingAsync),
                Case("template_of_a_duty", "Which template an employee with several duties uses, duty by duty", TestTags.Positive, TemplateRulesAsync),
                Case("security_review_decides_nothing", "SecurityReview is no verifying duty, takes no verdict and is told to fix nothing", TestTags.Negative, SecurityRulesAsync),
                Case("managers_know_their_reports", "The managers' instructions name the new reports; an untouched stored copy of any release upgrades once, an edited one stays", TestTags.Positive, ManagersAsync),
                Case("hiring_templates", "Built-in hiring templates do not take the name of a library role or of a template the tenant has", TestTags.Negative, HiringAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Security reviews, documentation, research and triage", cases);
        }

        private static async Task JoinsAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            Dictionary<string, Employee> before = (await AllAsync(fx)).ToDictionary(e => e.Id);
            await Seeds(fx).SeedTenantAsync(_Tenant);

            List<Employee> after = await AllAsync(fx);
            AssertEqual("Researcher,Security Engineer,Triager", String.Join(",", after.Where(e => !before.ContainsKey(e.Id)).Select(e => e.Name).OrderBy(n => n, StringComparer.Ordinal)));
            foreach (DutyEnum duty in _NewRoles)
            {
                CompanyRole role = CompanyStructure.ForDuty(duty)!;
                Employee made = after.Single(e => e.Name == role.Name);
                AssertEqual(duty, made.Duties.Single());
                AssertEqual(role.PromptTemplateName, made.PromptTemplateName);
                AssertTrue(made.IsBuiltIn && made.Shared && !made.HasOffice, role.Name);
                AssertEqual(duty == DutyEnum.SecurityReview ? "Engineering Manager" : "VP Product", after.Single(e => e.Id == made.ParentEmployeeId).Name, "manager of " + role.Name);
            }

            Employee writer = after.Single(e => e.Name == "Technical Writer");
            AssertEqual("Record,Document", String.Join(",", writer.Duties), "the new duty comes last");
            AssertEqual("employee.recorder", writer.PromptTemplateName, "its template stays");
            AssertEqual(CompanyStructure.Find("technical-writer")!.Description, writer.Description, "Armada's own description is brought up to date");
            EmployeeRevision revision = (await fx.Db.EmployeeRevisions.ReadAsync(_Tenant, writer.CurrentRevisionId!))!;
            AssertEqual(EmployeeRevisionOriginEnum.Upgrade, revision.Origin);
            foreach (string manager in new[] { "Engineering Manager", "VP Product" })
                AssertContains(manager == "VP Product" ? "Triager" : "Security Engineer", after.Single(e => e.Name == manager).Description ?? "", manager);
            foreach (Employee other in after.Where(e => before.ContainsKey(e.Id) && !new[] { "Technical Writer", "Engineering Manager", "VP Product" }.Contains(e.Name)))
                AssertEqual(before[other.Id].CurrentRevisionId, other.CurrentRevisionId, other.Name + " is untouched");

            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "a second start");
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "a third start");
        }

        private static async Task ConcurrentAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            EmployeeSeedService seeds = Seeds(fx);
            int[] written = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => seeds.SeedTenantAsync(_Tenant))));
            AssertEqual(1, written.Count(w => w > 0), "one start did the work: " + String.Join(",", written));
            List<Employee> after = await AllAsync(fx);
            foreach (DutyEnum duty in _NewRoles.Append(DutyEnum.Document))
                AssertEqual(1, after.Count(e => e.Duties.Contains(duty)), "one holds " + duty);
            Employee writer = after.Single(e => e.Name == "Technical Writer");
            AssertEqual("Record,Document", String.Join(",", writer.Duties));
            EnumerationResult<EmployeeRevision> revisions = await fx.Db.EmployeeRevisions.EnumerateAsync(_Tenant, writer.Id, new EnumerationQuery(100));
            AssertEqual(1, revisions.Objects.Count(r => r.Definition.Duties.Contains(DutyEnum.Document)), "one revision gave it");
        }

        private static async Task RemovedAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            await Seeds(fx).SeedTenantAsync(_Tenant);
            foreach (DutyEnum duty in _NewRoles)
                await DutiesAsync(fx, CompanyStructure.ForDuty(duty)!.Name, DutyEnum.General);
            await DutiesAsync(fx, "Technical Writer", DutyEnum.Record);
            int count = (await AllAsync(fx)).Count;
            for (int start = 0; start < 3; start++) AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "start " + start);
            AssertEqual(count, (await AllAsync(fx)).Count);
            AssertEqual("Record", String.Join(",", (await NamedAsync(fx, "Technical Writer")).Duties));

            // The duty must stay away however many changes follow its removal.
            for (int i = 0; i < 120; i++)
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Technical Writer")).Id, new EmployeeUpdateRequest { Description = "Edit " + i }));
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "after more revisions than one page holds");
            StageEmployeeResolution named = await ResolveAsync(fx, "Technical Writer", null);
            AssertEqual(DutyEnum.Record, named.Duty, "without the duty, the Technical Writer records again");
        }

        private static async Task CustomizedAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            Employee writer = await NamedAsync(fx, "Technical Writer");
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, writer.Id, new EmployeeUpdateRequest
            {
                Description = "Our historian.", PromptTemplateName = "employee.worker", Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Record }
            }));
            await Seeds(fx).SeedTenantAsync(_Tenant);
            writer = await NamedAsync(fx, "Technical Writer");
            AssertEqual("Build,Record,Document", String.Join(",", writer.Duties));
            AssertEqual("Our historian.", writer.Description);
            AssertEqual("employee.worker", writer.PromptTemplateName);
        }

        private static async Task OwnNamesAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            Dictionary<string, Employee> own = new Dictionary<string, Employee>(StringComparer.Ordinal);
            foreach (string name in new[] { "Security Engineer", "Researcher", "Triager" })
                own[name] = await fx.HireAsync(fx.AdminA, name);
            await Seeds(fx).SeedTenantAsync(_Tenant);
            foreach (KeyValuePair<string, Employee> mine in own)
            {
                Employee kept = await NamedAsync(fx, mine.Key);
                AssertEqual(mine.Value.Id, kept.Id);
                AssertEqual(mine.Value.CurrentRevisionId, kept.CurrentRevisionId, mine.Key + " is left as it was");
                AssertTrue((await NamedAsync(fx, mine.Key + " (built-in)")).IsBuiltIn);

                StageEmployeeResolution mission = await ResolveAsync(fx, mine.Key, null);
                AssertEqual(kept.Id, mission.Employee?.Id, "work that names it goes to it");
                AssertEqual(kept.Duties[0], mission.Duty, "with the duty it always did, not the one the name has now");
                StageEmployeeResolution stage = await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.AdminA.UserId, Stage = new PipelineStage(1, mine.Key) });
                AssertEqual(kept.Id, stage.Employee?.Id, "and so does a stage");
                AssertEqual(kept.Duties[0], stage.Duty);
            }

            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "a second start");
        }

        private static async Task FlatAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            await Seeds(fx).SeedTenantAsync(_Tenant);
            AssertEqual(before.Count, (await AllAsync(fx)).Count, "nobody is added");
            Employee recorder = await NamedAsync(fx, "Recorder");
            AssertEqual("Record,Document", String.Join(",", recorder.Duties));
            AssertEqual(DutyEnum.Record, (await ResolveAsync(fx, "Recorder", null)).Duty, "its name stands for recording");
            AssertEqual(DutyEnum.Record, (await ResolveAsync(fx, recorder.Id, null)).Duty, "also by its id");
            AssertEqual(DutyEnum.Document, (await ResolveAsync(fx, "Technical Writer", null)).Duty, "the new name finds it and means documentation");
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
                AssertEqual(duty, (await RefusedAsync(fx, duty)).Duty, "nobody has it here");
            await DutiesAsync(fx, "Recorder", DutyEnum.Record);
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "and it stays away once removed");
        }

        private static async Task BuiltInAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
            {
                Employee builtIn = await NamedAsync(fx, CompanyStructure.ForDuty(duty)!.Name);
                AssertEqual(builtIn.Id, (await ResolveAsync(fx, null, duty)).Employee?.Id, "a mission");
                AssertEqual(builtIn.Id, (await StageAsync(fx, duty, null)).Employee?.Id, "a stage");
                Employee ceo = await NamedAsync(fx, "CEO");
                AssertEqual(builtIn.Id, (await StageAsync(fx, duty, ceo.Id)).Employee?.Id, "a stage of an executive");

                await DutiesAsync(fx, builtIn.Name, DutyEnum.General);
                AssertEqual(duty, (await RefusedAsync(fx, duty)).Duty, "nobody has the duty now");
                AssertEqual(duty, (await RefusedAsync(fx, duty, true)).Duty, "a stage is refused too");
            }

            AssertEqual("Security Engineer", (await ResolveAsync(fx, null, DutyEnum.SecurityReview)).Employee?.Name);
            AssertEqual("Technical Writer", (await ResolveAsync(fx, null, DutyEnum.Document)).Employee?.Name);
            AssertEqual("Technical Writer", (await ResolveAsync(fx, null, DutyEnum.Record)).Employee?.Name);
        }

        private static async Task OwnKeepsAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            Employee ceo = await NamedAsync(fx, "CEO");
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
            {
                Employee own = await fx.HireAsync(fx.AdminA, "Our " + duty);
                await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, own.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { duty }, Shared = true }));
                // A stage could be saved with the name of nobody; it always went by its duty.
                PipelineStage unnamed = new PipelineStage(1, CompanyStructure.ForDuty(duty)!.Name) { Duty = duty };
                for (int start = 0; start < 3; start++)
                {
                    if (start > 0) await Seeds(fx).SeedTenantAsync(_Tenant);
                    string when = duty + (start == 0 ? " before the upgrade" : " after start " + start);
                    AssertEqual(own.Id, (await ResolveAsync(fx, null, duty)).Employee?.Id, "a mission, " + when);
                    AssertEqual(own.Id, (await StageAsync(fx, duty, null)).Employee?.Id, "a person's stage, " + when);
                    AssertEqual(own.Id, (await StageAsync(fx, duty, ceo.Id)).Employee?.Id, "an executive's stage, " + when);
                    AssertEqual(own.Id, (await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.AdminA.UserId, Stage = unnamed })).Employee?.Id, "a stage that has only the name, " + when);
                }

                Employee builtIn = await NamedAsync(fx, CompanyStructure.ForDuty(duty)!.Name);
                AssertEqual(builtIn.Id, (await ResolveAsync(fx, builtIn.Name, null)).Employee?.Id, "naming the built-in one gives it the work");
                PipelineStage chosen = new PipelineStage(1, builtIn.Name) { Duty = duty, EmployeeId = builtIn.Id };
                AssertEqual(builtIn.Id, (await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.AdminA.UserId, Stage = chosen })).Employee?.Id, "a stage saved for it too");
            }
        }

        private static async Task OtherBuiltInAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx);
            Employee manager = await NamedAsync(fx, "Product Manager");
            await DutiesAsync(fx, manager.Name, DutyEnum.Specify, DutyEnum.Research);
            await Seeds(fx).SeedTenantAsync(_Tenant);
            AssertEqual(DutyEnum.Research, (await NamedAsync(fx, "Researcher")).Duties.Single());
            AssertEqual(manager.Id, (await ResolveAsync(fx, null, DutyEnum.Research)).Employee?.Id, "the person's choice comes first");
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "a second start");
        }

        private static async Task WriterDutyAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            Employee writer = await NamedAsync(fx, "Technical Writer");
            StageEmployeeResolver resolver = new StageEmployeeResolver(fx.Db);
            foreach (string named in new[] { "Technical Writer", " technical writer ", writer.Id })
            {
                StageEmployeeResolution found = await ResolveAsync(fx, named, null);
                AssertEqual(writer.Id, found.Employee?.Id, named);
                AssertEqual(DutyEnum.Document, found.Duty, named);
            }

            AssertEqual(DutyEnum.Record, (await ResolveAsync(fx, "Recorder", null)).Duty, "its earlier name");
            AssertEqual(DutyEnum.Record, (await ResolveAsync(fx, writer.Id, DutyEnum.Record)).Duty, "asked for");
            AssertEqual(DutyEnum.Document, (await ResolveAsync(fx, "Recorder", DutyEnum.Document)).Duty, "asked for by the other name");
            foreach (PipelineStage stage in new[] { new PipelineStage(1, "Recorder"), new PipelineStage(1, "Technical Writer"), new PipelineStage(1, "Technical Writer") { EmployeeId = writer.Id, Duty = DutyEnum.Record } })
            {
                AssertEqual(DutyEnum.Record, (await resolver.ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Stage = stage })).Duty, "a stage of " + stage.EmployeeName);
                AssertEqual(DutyEnum.Record, (await resolver.ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Stage = stage, Employee = "Technical Writer" })).Duty, "also when the voyage names it");
            }

            AssertEqual(DutyEnum.Document, (await resolver.ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Stage = new PipelineStage(1, "Technical Writer") { EmployeeId = writer.Id, Duty = DutyEnum.Document } })).Duty, "a stage with the duty");

            Mission record = new Mission("Remember", "Remember it.") { TenantId = _Tenant, EmployeeId = writer.Id, EmployeeName = writer.Name, Duty = DutyEnum.Record };
            await resolver.ReassignAsync(record, "Technical Writer", null);
            AssertEqual(DutyEnum.Record, record.Duty, "a recording mission keeps its duty");
            Mission build = new Mission("Build", "Build it.") { TenantId = _Tenant, Duty = DutyEnum.Build };
            await resolver.ReassignAsync(build, "Technical Writer", null);
            AssertEqual(DutyEnum.Document, build.Duty, "other work given to it is documentation");
        }

        private static async Task PipelinesAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            await new PipelineSeedService(fx.Db, LocalLogging.Create()).SeedAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            foreach (string name in new[] { "Recorded", "FullPipeline" })
            {
                Pipeline pipeline = (await fx.Db.Pipelines.ReadByNameAsync(name))!;
                PipelineStage last = pipeline.Stages.OrderBy(s => s.Order).Last();
                StageEmployeeResolution resolved = await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Stage = last });
                AssertEqual(writer.Id, resolved.Employee?.Id, name);
                AssertEqual(DutyEnum.Record, resolved.Duty, name + " still records");
                AssertFalse(pipeline.Stages.Any(s => s.Duty == DutyEnum.Document || s.Duty == DutyEnum.SecurityReview), name + " got no new stage");
            }
        }

        private static async Task PromptAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("docs", "https://example.invalid/docs.git") { TenantId = _Tenant });

            string document = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Document);
            AssertContains(_DocumentText, document);
            foreach (string heading in new[] { "Documents Changed", "Accuracy Checks", "Residual Gaps" }) AssertContains(heading, document);
            foreach (string foreign in new[] { _RecordText, "create_memory", "Armada Recorder", "distill", "consolidat" }) AssertFalse(document.Contains(foreign, StringComparison.OrdinalIgnoreCase), "a Document stage reads '" + foreign + "'");
            // Every employee but the Recorder is asked to look up what is known; that records nothing.
            AssertContains("## Recall Existing Memory", document);
            string record = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Record);
            AssertContains(_RecordText, record);
            AssertFalse(record.Contains(_DocumentText, StringComparison.Ordinal) || record.Contains("Documents Changed", StringComparison.Ordinal), "a Record stage writes no documents");
            AssertTrue(DutyToolScope.ForDuty(DutyEnum.Record).Contains("create_memory"));
            AssertFalse(DutyToolScope.ForDuty(DutyEnum.Document).Any(t => t == "create_memory" || t == "update_memory" || t == "delete_memory"), "nor has it the tools");

            // A person's own instructions, and what a project profile adds, belong to the first duty.
            await fx.Db.PromptTemplates.CreateAsync(new PromptTemplate("employee.our_recorder", "Record like OUR HOUSE does.") { Category = "employee" });
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, writer.Id, new EmployeeUpdateRequest { PromptTemplateName = "employee.our_recorder" }));
            await fx.Db.ProjectProfiles.CreateAsync(new ProjectProfile
            {
                TenantId = _Tenant, Name = "Profile", Scope = ProjectProfileScopeEnum.Vessel, VesselId = vessel.Id, IsDefault = true,
                EmployeeOverrides = new List<EmployeeOverride> { new EmployeeOverride { EmployeeName = "Technical Writer", AdditionalInstructions = "REMEMBER THE PROFILE." } }
            });
            writer = await NamedAsync(fx, "Technical Writer");
            record = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Record);
            AssertContains("OUR HOUSE", record);
            AssertContains("REMEMBER THE PROFILE", record);
            document = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Document);
            AssertContains(_DocumentText, document);
            AssertFalse(document.Contains("OUR HOUSE", StringComparison.Ordinal) || document.Contains("REMEMBER THE PROFILE", StringComparison.Ordinal), "they do not reach a Document stage");

            await DutiesAsync(fx, "Technical Writer", DutyEnum.Document);
            document = await InstructionsAsync(fx, templates, vessel, await NamedAsync(fx, "Technical Writer"), DutyEnum.Document);
            AssertContains("OUR HOUSE", document, "with Document alone, the person's instructions are for it");
            AssertContains("REMEMBER THE PROFILE", document);
        }

        private static async Task DocumentWithModelContextAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            Vessel created = await fx.Db.Vessels.CreateAsync(new Vessel("docs-with-context", "https://example.invalid/docs.git")
            {
                TenantId = _Tenant, EnableModelContext = true, ModelContext = "The documentation describes the public CLI."
            });
            Vessel vessel = (await fx.Db.Vessels.ReadAsync(created.Id))!;
            AssertTrue(vessel.EnableModelContext, "the enabled setting survives storage");
            string record = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Record);
            AssertContains(_RecordText, record);
            AssertContains("update_vessel_context", record, "Record keeps its memory instructions");

            string document = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Document);
            AssertContains(_DocumentText, document);
            AssertContains("## Recall Existing Memory", document, "reading existing context remains available");
            AssertFalse(document.Contains("call `update_vessel_context` with `modelContext`", StringComparison.Ordinal),
                "Document must not be instructed to record vessel memory when model context is enabled");
            AssertFalse(document.Contains("## Model Context Updates", StringComparison.Ordinal), "nor is the heading left behind");
            AssertContains("model-context.md` in your worktree", document, "the recorded context is still read");
            foreach (DutyEnum duty in new[] { DutyEnum.Build, DutyEnum.SecurityReview })
                AssertContains("## Model Context Updates", await InstructionsAsync(fx, templates, vessel, writer, duty), duty + " is told as before");

            // Without a template service the built-in text is used.
            AssertContains("update_vessel_context", await InstructionsAsync(fx, null, vessel, writer, DutyEnum.Record), "Record without a template service");
            AssertFalse((await InstructionsAsync(fx, null, vessel, writer, DutyEnum.Document)).Contains("update_vessel_context", StringComparison.Ordinal), "Document without a template service");
        }

        private static async Task DocumentWithPinnedNotesAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Employee writer = await NamedAsync(fx, "Technical Writer");
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("docs-with-notes", "https://example.invalid/docs.git") { TenantId = _Tenant, EnableModelContext = true });
            await new EmployeeMemoryService(fx.Db, new ArmadaSettings().Memory, LocalLogging.Create()).CreateAsync(fx.AdminA, writer.Id,
                new MemoryNoteRequest { MemoryScope = MemoryScopeEnum.Employee, Content = "HOUSE-TERMS: say vessel.", Pinned = true });

            string document = await InstructionsAsync(fx, templates, vessel, writer, DutyEnum.Document);
            AssertContains("HOUSE-TERMS", document, "the pinned note is read");
            AssertContains("Everything else you remember is behind search_memory. Search it before you guess.", document);
            foreach (string directive in new[] { "create_memory", "update_vessel_context" }) AssertFalse(document.Contains(directive, StringComparison.Ordinal), "a Document stage is told of " + directive);
            foreach (DutyEnum duty in new[] { DutyEnum.Record, DutyEnum.Build })
                AssertContains("Search it before you guess, and write what you learn with create_memory.", await InstructionsAsync(fx, templates, vessel, writer, duty), duty + " is told as before");
        }

        private static async Task TriagerWordingAsync(EmployeeFixture fx)
        {
            await new PromptTemplateService(fx.Db, LocalLogging.Create()).SeedDefaultsAsync();
            string manager = (await fx.Db.PromptTemplates.ReadByNameAsync(CompanyStructure.VpProductTemplate))!.Content;
            string[] texts =
            {
                manager.Split('\n').Single(l => l.Contains("duty Triage", StringComparison.Ordinal)),
                CompanyStructure.Find("triager")!.Description,
                (await fx.Db.PromptTemplates.ReadByNameAsync(DutyCatalog.TriageTemplateName))!.Description!
            };
            string contract = NoCodeContracts.For(StageSubmissionKindEnum.Triage);
            foreach (string field in new[] { "Classification", "Priority", "Duplicates", "Routing" })
            {
                AssertContains("## " + field + ":", contract);
                foreach (string text in texts) AssertContains(field.ToLowerInvariant(), text);
            }

            foreach (string text in texts) AssertFalse(text.Contains("reproduction", StringComparison.Ordinal) || text.Contains("severity", StringComparison.Ordinal), text);
        }

        private static Task TemplateRulesAsync(EmployeeFixture fx)
        {
            AssertNull(DutyPrompts.TemplateFor(null, DutyEnum.Build), "nobody");
            TemplateIs(" employee.recorder ", DutyEnum.Record, "employee.recorder", DutyEnum.Record, DutyEnum.Document);
            TemplateIs("employee.recorder", DutyEnum.Document, null, DutyEnum.Record, DutyEnum.Document);
            TemplateIs("employee.recorder", DutyEnum.Document, null, DutyEnum.Document, DutyEnum.Record);
            TemplateIs("employee.documentation_writer", DutyEnum.Document, "employee.documentation_writer", DutyEnum.Record, DutyEnum.Document);
            TemplateIs("employee.documentation_writer", DutyEnum.Record, null, DutyEnum.Record, DutyEnum.Document);
            TemplateIs("ours", DutyEnum.Document, null, DutyEnum.Record, DutyEnum.Document);
            TemplateIs("ours", DutyEnum.Record, "ours", DutyEnum.Record, DutyEnum.Document);
            TemplateIs("ours", DutyEnum.Document, "ours", DutyEnum.Document);
            TemplateIs("ours", DutyEnum.SecurityReview, null, DutyEnum.Build, DutyEnum.SecurityReview);
            TemplateIs("ours", DutyEnum.Test, "ours", DutyEnum.Build, DutyEnum.Test);
            TemplateIs("employee.worker", DutyEnum.Test, "employee.worker", DutyEnum.Build, DutyEnum.Test);
            TemplateIs("employee.worker", DutyEnum.Research, "employee.worker", DutyEnum.Research);
            return Task.CompletedTask;
        }

        private static void TemplateIs(string template, DutyEnum duty, string? expected, params DutyEnum[] duties)
        {
            Employee employee = new Employee("E", "employee.worker") { Duties = duties.ToList() };
            employee.PromptTemplateName = template;
            AssertEqual(expected ?? "(the duty's)", DutyPrompts.TemplateFor(employee, duty) ?? "(the duty's)", template + " with " + String.Join(",", duties) + " for " + duty);
        }

        private static async Task SecurityRulesAsync(EmployeeFixture fx)
        {
            DutyDefinition row = DutyCatalog.For(DutyEnum.SecurityReview);
            AssertFalse(row.Verifies, "its result never decides whether work lands");
            AssertFalse(row.CanReportBlocked, "nor sends work back");
            AssertEqual("Judge", String.Join(",", DutyCatalog.Rows.Where(r => r.Verifies).Select(r => r.Duty)), "the Judge alone does");
            AssertEqual(StageSubmissionKindEnum.Result, StageSubmissionTools.KindFor(DutyEnum.SecurityReview));
            foreach (string rule in new[] { "You do not fix it", "commit nothing", "severity", "does not approve or block the work" }) AssertContains(rule, DutyCatalog.SecurityReviewPrompt);
            foreach (string rule in new[] { "Do not change application code", "against the code", "Commit the documents" }) AssertContains(rule, DutyCatalog.DocumentPrompt);
            foreach (string prompt in new[] { DutyCatalog.SecurityReviewPrompt, DutyCatalog.DocumentPrompt, DutyCatalog.ResearchPrompt, DutyCatalog.TriagePrompt })
                AssertTrue(prompt.All(c => c < 128), "plain ASCII");

            await Seeds(fx).SeedTenantAsync(_Tenant);
            PromptTemplateService templates = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync();
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("shop", "https://example.invalid/shop.git") { TenantId = _Tenant });
            string audit = await InstructionsAsync(fx, templates, vessel, await NamedAsync(fx, "Security Engineer"), DutyEnum.SecurityReview, MissionModeEnum.Audit);
            AssertContains("You are an Armada security engineer agent", audit);
            AssertContains("READ-ONLY", audit);
            AssertContains("Exploit Paths", audit);
            AssertFalse(audit.Contains("[ARMADA:VERDICT]", StringComparison.Ordinal), "it is asked for no verdict");
        }

        private static async Task ManagersAsync(EmployeeFixture fx)
        {
            PromptTemplateService service = new PromptTemplateService(fx.Db, LocalLogging.Create());
            await service.SeedDefaultsAsync();
            foreach (KeyValuePair<string, string[]> manager in new Dictionary<string, string[]>
            {
                [CompanyStructure.EngineeringManagerTemplate] = new[] { "## Operations Work", "## Security Reviews" },
                [CompanyStructure.VpProductTemplate] = new[] { "## Research, Triage and Documentation" }
            })
            {
                PromptTemplate stored = (await fx.Db.PromptTemplates.ReadByNameAsync(manager.Key))!;
                string shipped = stored.Content;
                foreach (string report in manager.Key == CompanyStructure.VpProductTemplate ? new[] { "Researcher", "Triager", "duty Document" } : new[] { "Security Engineer", "duty SecurityReview" }) AssertContains(report, shipped);
                string earlier = shipped;
                foreach (string heading in manager.Value.Reverse())
                {
                    int start = earlier.IndexOf(heading, StringComparison.Ordinal);
                    earlier = earlier.Remove(start, earlier.IndexOf("\n\n", start, StringComparison.Ordinal) + 2 - start);
                    foreach (string copy in new[] { earlier, earlier.Replace("## Recall Existing Memory", "## Our Own Rules", StringComparison.Ordinal) })
                    {
                        stored.Content = copy;
                        await fx.Db.PromptTemplates.UpdateAsync(stored);
                        await service.SeedDefaultsAsync();
                        string now = (await fx.Db.PromptTemplates.ReadByNameAsync(manager.Key))!.Content;
                        if (copy == earlier) AssertEqual(shipped, now, manager.Key + " without " + heading + " upgrades");
                        else AssertFalse(now.Contains(heading, StringComparison.Ordinal), "an edited copy of " + manager.Key + " is not given the section");
                    }
                }
            }
        }

        private static async Task HiringAsync(EmployeeFixture fx)
        {
            foreach (string name in new[] { "security-engineer", "devops-engineer" })
            {
                AssertNotNull(EmployeeTemplateLibrary.Find(name), name + " is a library role");
                AssertFalse(EmployeeTemplateService.BuiltIn().Any(t => t.Name == name), "no built-in template takes its name");
                AssertTrue(EmployeeTemplateService.BuiltIn().Any(t => t.Name == name + "-built-in"), name);
            }

            AssertEqual(EmployeeTemplateService.BuiltIn().Count, EmployeeTemplateService.BuiltIn().Select(t => t.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count(), "names are unique");
            AssertTrue((await EmployeeTemplateService.FindAsync(fx.Db, _Tenant, "researcher"))!.Id.StartsWith(EmployeeTemplateService.BuiltInIdPrefix, StringComparison.Ordinal), "the built-in one by name");
            EmployeeTemplate own = await fx.Db.EmployeeTemplates.CreateAsync(new EmployeeTemplate { TenantId = _Tenant, Name = "researcher" });
            AssertEqual(own.Id, (await EmployeeTemplateService.FindAsync(fx.Db, _Tenant, "researcher"))!.Id, "a template the tenant had before keeps its name");
        }

        private static async Task<string> InstructionsAsync(EmployeeFixture fx, IPromptTemplateService? templates, Vessel vessel, Employee employee, DutyEnum duty, MissionModeEnum mode = MissionModeEnum.Implementation)
        {
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission(duty + " work", "Do it.")
            {
                TenantId = _Tenant, VesselId = vessel.Id, EmployeeId = employee.Id, EmployeeName = employee.Name, Duty = duty, Mode = mode
            });
            StubGitService git = new StubGitService();
            ArmadaSettings settings = new ArmadaSettings();
            DockService docks = new DockService(LocalLogging.Create(), fx.Db, settings, git);
            MissionService missions = new MissionService(LocalLogging.Create(), fx.Db, settings, docks, new CaptainService(LocalLogging.Create(), fx.Db, settings, git, docks), templates, git);
            string directory = TestTemp.NewDirectory("duty-prompt");
            try
            {
                await missions.GenerateClaudeMdAsync(directory, mission, vessel);
                return await File.ReadAllTextAsync(Path.Combine(directory, "CLAUDE.md"));
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        // The company structure of the release before: without the three roles, and the Technical Writer with one duty.
        private static async Task OlderCompanyAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> made = new Dictionary<string, Employee>();
            foreach (CompanyRole role in CompanyStructure.Roles.Where(r => !_NewRoles.Contains(r.StaffDuty ?? DutyEnum.General)))
            {
                Employee employee = new Employee(role.Name, role.PromptTemplateName)
                {
                    TenantId = _Tenant, IsBuiltIn = true, HasOffice = role.IsExecutive, Shared = !role.IsExecutive, Title = role.Title,
                    Duties = role.StaffDuty.HasValue ? new List<DutyEnum> { role.StaffDuty.Value } : role.Duties.ToList(),
                    Description = role.IsExecutive ? role.Description : role.PreviousDescription ?? role.Description,
                    ParentEmployeeId = role.ManagerKey == null ? null : made[role.ManagerKey].Id
                };
                if (role.Key == "vp-engineering") employee.Description = role.Description;
                made[role.Key] = await fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);
            }
        }

        private static Task<StageEmployeeResolution> ResolveAsync(EmployeeFixture fx, string? employee, DutyEnum? duty)
        {
            return new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.AdminA.UserId, Employee = employee, Duty = duty });
        }

        private static Task<StageEmployeeResolution> StageAsync(EmployeeFixture fx, DutyEnum duty, string? dispatcherId)
        {
            return new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, UserId = fx.AdminA.UserId, Stage = new PipelineStage(1, duty.ToString()) { Duty = duty }, DispatchingEmployeeId = dispatcherId });
        }

        private static async Task<NoEmployeeForDutyException> RefusedAsync(EmployeeFixture fx, DutyEnum duty, bool stage = false)
        {
            try
            {
                StageEmployeeResolution found = stage ? await StageAsync(fx, duty, null) : await ResolveAsync(fx, null, duty);
                throw new AssertionException(duty + " went to " + (found.Employee?.Name ?? "nobody") + " instead of being refused");
            }
            catch (NoEmployeeForDutyException ex)
            {
                return ex;
            }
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

        private static EmployeeSeedService Seeds(EmployeeFixture fx)
        {
            return new EmployeeSeedService(fx.Db, fx.Employees, LocalLogging.Create());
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
