namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Organization;
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The duty catalog (AG-1.2, AG-1.3). Every duty has one row and every row has an expectation here. The expectations
    /// were taken from 1.8.0 before behavior moved from employee names to duties, so a change to what a built-in employee
    /// owes, sees or recovers as fails this suite.
    /// </summary>
    public sealed class DutyCatalogSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_duty_has_a_row", "Every duty has exactly one catalog row", () =>
            {
                AssertEqual(String.Join(",", Enum.GetValues<DutyEnum>()), String.Join(",", DutyCatalog.Rows.Select(r => r.Duty)), "one row per duty, in order");
                foreach (DutyDefinition row in DutyCatalog.Rows)
                {
                    AssertTrue(ReferenceEquals(row, DutyCatalog.For(row.Duty)), row.Duty + " resolves to its row");
                    AssertTrue(row.ToolScope.Count > 0, row.Duty + " has a tool scope");
                    AssertTrue(row.WorkspaceKinds.Count > 0, row.Duty + " accepts a workspace");
                }
                AssertThrows<ArgumentOutOfRangeException>(() => DutyCatalog.For((DutyEnum)999), "a duty without a row is refused");
                AssertThrows<ArgumentOutOfRangeException>(() => DutyCatalog.BuiltInEmployeeName(DutyEnum.General), "General has no built-in employee");
                return Task.CompletedTask;
            }));

            cases.Add(Case("every_row_has_a_test", "Every catalog row has an expectation in this suite", () =>
            {
                foreach (DutyDefinition row in DutyCatalog.Rows)
                    AssertEqual(1, _Expectations.Count(e => e.Duty == row.Duty), row.Duty + " needs one expectation in DutyCatalogSuite");
                AssertEqual(DutyCatalog.Rows.Count, _Expectations.Count, "no expectation without a row");
                return Task.CompletedTask;
            }));

            cases.Add(Case("every_built_in_employee_is_seeded", "Every built-in employee of the catalog is in the company structure with the duty", () =>
            {
                List<DutyEnum> missing = DutyCatalog.Rows.Where(r => r.BuiltInEmployeeName != null && !CompanyStructure.Roles.Any(s => s.Name == r.BuiltInEmployeeName && s.Duties.Contains(r.Duty))).Select(r => r.Duty).ToList();
                AssertTrue(missing.Count == 0, "Add to CompanyStructure.Roles (docs/DUTIES.md, step 3): " + String.Join(", ", missing));
                return Task.CompletedTask;
            }));

            cases.Add(Case("every_written_list_has_each_duty", "Every client, help text and document that lists the duties by hand has them all", () =>
            {
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, string> place in _WrittenLists)
                {
                    string text = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), place.Key)).ReplaceLineEndings("\n");
                    int start = text.IndexOf(place.Value, StringComparison.Ordinal);
                    AssertTrue(start >= 0, place.Key + " no longer holds '" + place.Value + "'; correct _WrittenLists in DutyCatalogSuite");
                    int end = text.IndexOf(place.Key.StartsWith("docs/", StringComparison.Ordinal) ? "\n\n" : "\n", start, StringComparison.Ordinal);
                    string list = end < 0 ? text.Substring(start) : text.Substring(start, end - start);
                    // A list of the kinds of work a mission is names only the duties that run as missions.
                    foreach (DutyEnum duty in Enum.GetValues<DutyEnum>().Where(d => !_MissionLists.Contains(place.Key) || DutyCatalog.For(d).RunsAs == DutyRunKindEnum.Mission))
                        if (!Regex.IsMatch(list, "\\b" + duty + "\\b")) missing.Add(duty + " in " + place.Key + ", at '" + place.Value + "'");
                    if (_MissionLists.Contains(place.Key))
                        foreach (DutyDefinition turn in DutyCatalog.Rows.Where(r => r.RunsAs == DutyRunKindEnum.Turn))
                            if (Regex.IsMatch(list, "\\b" + turn.Duty + "\\b")) missing.Add("not " + turn.Duty + ", which runs as turns, in " + place.Key);
                }
                AssertTrue(missing.Count == 0, "Add (docs/DUTIES.md, step 5):\n" + String.Join("\n", missing));
                return Task.CompletedTask;
            }));

            foreach (DutyExpectation expectation in _Expectations.Where(e => e.RunsAsTurn))
            {
                DutyExpectation e = expectation;
                cases.Add(Case("turn_duty_" + e.Duty.ToString().ToLowerInvariant(), e.Duty + " runs as turns of its own, with no workspace and no mission", async () =>
                {
                    DutyDefinition row = DutyCatalog.For(e.Duty);
                    AssertEqual(DutyRunKindEnum.Turn, row.RunsAs, "runs as turns");
                    AssertEqual("None", String.Join(",", row.WorkspaceKinds), "no workspace");
                    AssertNull(row.BuiltInEmployeeName, "no built-in employee");
                    AssertEqual(DutyEnum.General, DutyResolver.OfName(e.EmployeeName), "no name of 1.x implies it");
                    AssertFalse(row.EndsWithCompletionLine, "a turn ends with its reply");
                    AssertEqual(e.FallbackPromptSha256, Sha256(row.FallbackPrompt ?? String.Empty), "fallback prompt: " + row.FallbackPrompt);
                    string tools = "get_handoff_artifact,search_memory,mission_status,update_vessel_context,find_employees,get_agent_card,consult_employee,get_consult,send_message,escalate,file_finding,dispose_finding,verify_finding,schedule_wake,cancel_wake" + (e.OwnTools.Length > 0 ? "," + e.OwnTools : String.Empty);
                    AssertEqual(tools, String.Join(",", row.ToolScope), "tool scope");
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    await AssertThrowsAsync<ArgumentException>(() => new StageEmployeeResolver(db.Driver).ResolveAsync(new StageEmployeeRequest { TenantId = Constants.DefaultTenantId, Duty = e.Duty }), "a stage cannot ask for it");
                }));
            }

            foreach (DutyExpectation expectation in _Expectations.Where(e => !e.RunsAsTurn))
            {
                DutyExpectation e = expectation;
                cases.Add(Case("equals_1_8_0_" + e.Duty.ToString().ToLowerInvariant(), e.Duty + " behaves as " + (e.Duty <= DutyEnum.Record ? "the " + e.EmployeeName + " employee did in 1.8.0" : "its expectation says"), async () =>
                {
                    DutyDefinition row = DutyCatalog.For(e.Duty);

                    // Only the names of built-in employees imply a duty: those of 1.x, which the upgrade reads, and those of the company
                    // structure. A persona with any other name is custom.
                    // A second duty of an employee (Document of the Technical Writer) is not the one its name implies in storage.
                    bool named = row.BuiltInEmployeeName != null && e.ImpliedByName == null;
                    AssertEqual(e.ImpliedByName ?? (named ? e.Duty : DutyEnum.General), DutyResolver.OfName(e.EmployeeName), "the duty the name implies");
                    if (named && e.Duty != DutyEnum.General)
                    {
                        AssertEqual(e.EmployeeName, row.PreviousBuiltInEmployeeName ?? row.BuiltInEmployeeName, "built-in employee of 1.x");
                        AssertEqual(e.Duty, DutyResolver.OfName(row.BuiltInEmployeeName), "today's name implies the duty too");
                        AssertTrue(LegacyPersonaDuties.Matches(e.EmployeeName, row.BuiltInEmployeeName), "the old name and today's name the same employee");
                    }

                    AssertEqual(e.ContractSha256, Sha256(StageOutputContract.For(e.Duty)), "output contract: " + StageOutputContract.For(e.Duty));
                    AssertEqual(e.Sections, String.Join("|", StageOutputContract.RequiredSections(e.Duty)), "required sections");
                    AssertEqual(e.RoleSummarySha256, Sha256(StageOutputContract.RoleSummary(e.Duty)), "role summary: " + StageOutputContract.RoleSummary(e.Duty));
                    string fallback = await MissionPromptBuilder.RenderEmployeePromptBodyAsync(e.Duty, null, new Dictionary<string, string>(), null).ConfigureAwait(false);
                    AssertEqual(e.FallbackPromptSha256, Sha256(fallback), "fallback prompt: " + fallback);
                    AssertEqual(e.Template, MissionPromptBuilder.GetEmployeeTemplateName(e.Duty, e.EmployeeName), "prompt template");
                    AssertEqual(e.TemplateOfName ?? e.Template, MissionPromptBuilder.GetEmployeeTemplateName(e.EmployeeName), "the template convention agrees");

                    // 2.0.0 adds the directory and Agent Cards to every duty (AG-3.9).
                    string tools = "get_handoff_artifact,search_memory,mission_status,update_vessel_context,find_employees,get_agent_card,consult_employee,get_consult,send_message,escalate,file_finding,dispose_finding,verify_finding,schedule_wake,cancel_wake" + (e.OwnTools.Length > 0 ? "," + e.OwnTools : String.Empty);
                    AssertEqual(tools, String.Join(",", DutyToolScope.ForDuty(e.Duty)), "tool scope");
                    AssertEqual(e.Submits, StageSubmissionTools.KindFor(e.Duty), "submission kind");

                    AssertEqual(e.Recovery, RecoveryDecisionTable.KindOf(e.Duty), "recovery kind");
                    AssertEqual(e.Verifies, row.Verifies, "verifies");
                    AssertEqual(e.ReviewsOrPlans, row.ReviewsOrPlans, "reviews or plans");
                    AssertEqual(e.CanReportBlocked, VerifierContract.Applies(e.Duty), "can report blocked");
                    AssertEqual(e.EndsWithCompletionLine, CompletionLine.IsRequiredFor(e.Duty), "completion line");
                    AssertEqual(e.ProvenByRepository, OutputRepairService.IsRepositoryWorkStage(new Mission { EmployeeName = e.EmployeeName, Duty = named ? null : e.Duty }), "proven by the repository");
                    AssertEqual(e.ReadsByReference, MissionInstructionWriter.UsesReferences(e.Duty, new HandoffReader { CanReadFiles = true }, true), "reads by reference");

                    AssertEqual(e.EnvelopeSha256, Sha256(WorkerEnvelopeRules.PromptSection(new WorkerEnvelope { MaxFiles = 3 }, e.Duty)), "envelope section");
                    AssertEqual(e.HasFileLimit, WorkerEnvelopeRules.FileLimitSection(3, null, e.Duty).Length > 0, "file limit");
                    WorkerEnvelopeRules.EnsurePromptSection("prompt", e.Duty, "section", out bool appended);
                    AssertEqual(!e.HasFileLimit, appended, "a plan or verdict prompt always carries the envelope");

                    AssertEqual(e.Workspaces, String.Join(",", row.WorkspaceKinds), "the workspace kinds of a mission duty (AG-6.7)");
                    AssertEqual(DutyRunKindEnum.Mission, row.RunsAs, "runs as a mission");
                }));
            }

            cases.Add(Case("blank_name_is_general_or_build", "A mission without an employee has no contract, and submits and is checked as Build", () =>
            {
                foreach (string? blank in new string?[] { null, String.Empty, "  " })
                {
                    Mission mission = new Mission { EmployeeName = blank };
                    AssertEqual(DutyEnum.General, DutyResolver.Of(mission), "no one is named");
                    AssertEqual(DutyEnum.Build, DutyResolver.OfOrBuild(mission), "counted as Build");
                    AssertTrue(OutputRepairService.IsRepositoryWorkStage(mission), "judged by its repository");
                }
                AssertEqual(DutyEnum.General, DutyResolver.OfOrBuild(new Mission { EmployeeName = "Security Reviewer" }), "a custom employee is never Build");
                AssertEqual("employee.worker", MissionPromptBuilder.GetEmployeeTemplateName(DutyEnum.General, null), "its template is the Worker's");
                return Task.CompletedTask;
            }));

            cases.Add(Case("names_resolve_once", "Names resolve without regard to case or the old TestEngineer spelling, from every record that carries one", () =>
            {
                AssertEqual(DutyEnum.Test, LegacyPersonaDuties.DutyFor("TestEngineer"), "old spelling");
                AssertEqual(DutyEnum.Judge, LegacyPersonaDuties.DutyFor(" judge "), "case and spaces");
                AssertEqual(DutyEnum.General, LegacyPersonaDuties.DutyFor("Judge2"), "a name that only starts like a built-in one is custom");
                AssertEqual(DutyEnum.General, LegacyPersonaDuties.DutyFor(BuiltInEmployeeNames.QaEngineer), "a persona of 1.x with a name of the company structure was somebody's own");
                AssertEqual(DutyEnum.Build, LegacyPersonaDuties.DutyFor(BuiltInEmployeeNames.QaEngineer, "persona.worker"), "and keeps the duty of its template");
                AssertEqual(DutyEnum.Test, DutyResolver.OfName(BuiltInEmployeeNames.QaEngineer), "in 2.0 the name implies the duty");
                AssertEqual(LegacyPersonaDuties.KeyOf("Worker"), LegacyPersonaDuties.KeyOf(BuiltInEmployeeNames.SoftwareEngineer), "records from before and after the rename count together");
                AssertEqual("house judge", LegacyPersonaDuties.KeyOf(" House Judge "), "a custom name is its own key");
                Employee reviewer = new Employee(BuiltInEmployeeNames.CodeReviewer, "employee.judge") { IsBuiltIn = true };
                Employee own = new Employee("Judge", "custom");
                AssertEqual(reviewer.Id, LegacyPersonaDuties.Find("Judge", new[] { reviewer })?.Id, "the earlier name finds the built-in employee");
                AssertEqual(own.Id, LegacyPersonaDuties.Find("Judge", new[] { reviewer, own })?.Id, "unless somebody has the name now");
                AssertNull(LegacyPersonaDuties.Find("Judge", new[] { new Employee(BuiltInEmployeeNames.CodeReviewer, "custom") }), "a person's own employee has no earlier name");
                AssertEqual(DutyEnum.Plan, DutyResolver.Of(new PipelineStage(1, "Architect")), "pipeline stage");
                Employee engineer = new Employee(BuiltInEmployeeNames.ReleaseEngineer, "employee.release_engineer") { IsBuiltIn = true, Duties = new List<DutyEnum> { DutyEnum.Release } };
                Employee publisher = new Employee("Publisher", "custom") { Duties = new List<DutyEnum> { DutyEnum.Release } };
                Employee second = new Employee("Publisher 2", "custom") { Duties = new List<DutyEnum> { DutyEnum.Release } };
                AssertEqual(engineer.Id, ReleasePipeline.Publisher(null, new[] { engineer, reviewer })?.Id, "the built-in Release Engineer publishes for a tenant without a publisher");
                AssertEqual(publisher.Id, ReleasePipeline.Publisher(null, new[] { engineer, publisher })?.Id, "a tenant's own publisher still does");
                AssertNull(ReleasePipeline.Publisher(null, new[] { engineer, publisher, second }), "a person says which of two");
                AssertEqual(DutyEnum.Record, DutyResolver.Of(new StageOutcome { EmployeeName = "Recorder" }), "stage outcome");
                AssertEqual(DutyEnum.Lint, DutyResolver.Of(new MissionSummary { EmployeeName = "Linter" }), "mission summary");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.DutyCatalog",
                displayName: "Duty Catalog",
                cases: cases);
        }

        #endregion

        #region Private-Members

        // File and the text its list of duties starts with. A list in code is one line; one in a document ends at an empty line.
        private static readonly IReadOnlyList<KeyValuePair<string, string>> _WrittenLists = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("sdk/typescript/src/types/models.ts", "export type Duty ="),
            new KeyValuePair<string, string>("src/Armada.Dashboard/src/lib/duties.ts", "export const DUTIES:"),
            new KeyValuePair<string, string>("src/Armada.VSCode/src/surfaces/organization/organizationText.ts", "  dutiesHint:"),
            new KeyValuePair<string, string>("src/Armada.Helm/Commands/MissionCreateSettings.cs", "[Description(\"Kind of work the mission is:"),
            new KeyValuePair<string, string>("src/Armada.Helm/Commands/VoyageCreateSettings.cs", "[Description(\"Kind of work every mission is:"),
            new KeyValuePair<string, string>("docs/DUTIES.md", "| Duty | Built-in employee |"),
            new KeyValuePair<string, string>("docs/EMPLOYEES.md", "| Name | Reports to | Duty |"),
            new KeyValuePair<string, string>("docs/REST_API.md", "| `Duties` | `General`"),
            new KeyValuePair<string, string>("docs/TELEMETRY.md", "The `duty` label says")
        };

        // Lists of the kinds of work a mission is, which name only the duties that run as missions.
        private static readonly HashSet<string> _MissionLists = new HashSet<string>(StringComparer.Ordinal)
        {
            "src/Armada.Helm/Commands/MissionCreateSettings.cs",
            "src/Armada.Helm/Commands/VoyageCreateSettings.cs"
        };

        private static readonly IReadOnlyList<DutyExpectation> _Expectations = new List<DutyExpectation>
        {
            new DutyExpectation
            {
                Duty = DutyEnum.General,
                EmployeeName = "Custom Reviewer",
                ContractSha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                RoleSummarySha256 = "06d19228fcc3f49a515883ce03ea011744b3f5cce6d51650f0b4eb069d0c0f3b",
                FallbackPromptSha256 = "d3c2364d395403de80ff4cdfe4ac34e4ca2dc7a83f6e5f88eebc99db489a6b4a",
                Recovery = RecoveryDutyKindEnum.Work,
                Template = "employee.custom_reviewer"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Plan,
                EmployeeName = "Architect",
                ContractSha256 = "8a230c9729bd1f5ca3d9a412a706e654d8f256d914af5c0543b446f18f1ed913",
                RoleSummarySha256 = "6d0fe703c5e63e9e186e179c90fb74054d0a60c03a36675becca3c8ec5f268fd",
                FallbackPromptSha256 = "2453bd7519485336c23540ac5518d7eba30d2e48400940ed7d8109bf32bdb12a",
                EnvelopeSha256 = "d46b783a2df1725c127f6b1c55f23ec709488f4ad732402bab048c1bbef80cff",
                OwnTools = "voyage_status,armada_amend_plan,armada_submit_plan",
                Submits = StageSubmissionKindEnum.Plan,
                Recovery = RecoveryDutyKindEnum.Planning,
                Template = "employee.architect",
                ReviewsOrPlans = true,
                EndsWithCompletionLine = false,
                HasFileLimit = false
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Specify,
                EmployeeName = "Product Manager",
                ContractSha256 = "7b78418a8b2aa1463e403eee678c02e4ee1e874201af9431e0659ddca12fc86c",
                Sections = "Product Vision|Use Cases|Experience Requirements|Validation|Future Readiness",
                RoleSummarySha256 = "1d02e2fff790427a9178a54687007e92c323ccb6278b900e3343a016c650700c",
                FallbackPromptSha256 = "2378aed8051180cd63346201ad9901616e124c9a41155f651ee58319c5b2787a",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Recovery = RecoveryDutyKindEnum.Planning,
                Template = "employee.product_manager",
                ReviewsOrPlans = true
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Build,
                EmployeeName = "Worker",
                ContractSha256 = "b45ac7dfb2c32010d266fe01cbd7a9ef46e4d311c14c13336df72a24796d8a82",
                RoleSummarySha256 = "6e38852ccb1c52a3aeef6985b11e42c3a476287ec4d87c00eab300b1a952d0a2",
                FallbackPromptSha256 = "61bdb024b8c8a42f67a7c3cb593b47610eff78b42e194b47f880528987217f52",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Recovery = RecoveryDutyKindEnum.Work,
                Template = "employee.worker",
                ProvenByRepository = true,
                ReadsByReference = true
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Test,
                EmployeeName = "Test Engineer",
                ContractSha256 = "5229f08994f660deabdc42e04e0cc898fd13f40ae9eac1a6fffd74a587c804d4",
                Sections = "Coverage Added|Negative Paths|Residual Risks",
                RoleSummarySha256 = "6f6603e7e7ebba0bb5acc141c3addc9c75e0fa875fd5f3cc0a49d6e40195e1eb",
                FallbackPromptSha256 = "219a75919d345e431ce43c5e04ba667f1e5760b94ca8a31f905a611970319696",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Recovery = RecoveryDutyKindEnum.Work,
                Template = "employee.test_engineer",
                CanReportBlocked = true,
                ProvenByRepository = true,
                ReadsByReference = true
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Lint,
                EmployeeName = "Linter",
                ContractSha256 = "51b1ad9957f8d304ac0260a922e3d80c068cb1b34b120fe37913487743f4df29",
                Sections = "Code Style|Code Correctness|Documentation|Fixes Applied|Residual Issues",
                RoleSummarySha256 = "b1b60dcccf7e41708a9a750afa954d81754939daa447529428aeb5b0af97f3fe",
                FallbackPromptSha256 = "d47d8050b00f92194c1877631874372386787a84019277b0f2cdcd36e4805d90",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Recovery = RecoveryDutyKindEnum.Work,
                Template = "employee.linter",
                CanReportBlocked = true
            },
            new DutyExpectation
            {
                Duty = DutyEnum.ReviewUsability,
                EmployeeName = "Usability Engineer",
                ContractSha256 = "fad1509df4d488576c4ce81044764818d81ac420ecfc42104e9cef8b3711d29b",
                Sections = "Usability|Consistency|Edge Cases|Residual Risks",
                RoleSummarySha256 = "1237c337b217e871c9d151288b65b61a3add3089bfeea0face3223d74f096731",
                FallbackPromptSha256 = "a461f9fd7fa0e37b2697f3a5487d2168fc7242ab73b90a6588365b49b03f859b",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Recovery = RecoveryDutyKindEnum.Work,
                Template = "employee.usability_engineer",
                CanReportBlocked = true
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Judge,
                EmployeeName = "Judge",
                ContractSha256 = "eb87290975cba687b6f3914e79c90eb8e055e56b90662a594c923a7a79dc3896",
                Sections = "Correctness|Blast Radius|Source Fidelity|Verdict",
                RoleSummarySha256 = "b7eaab2ad3114891a04659b77566ffdddcbc1938c9706292849d6093b2d9ab2d",
                FallbackPromptSha256 = "2cc68f929631924e2162ed9d33b7973e9dc7e8bc92525fff9fe60c6f1ad1f21b",
                EnvelopeSha256 = "ca1df97514626eba0a9d105adaa8250eda249fffb2b904aa7c850e71e5ecd056",
                OwnTools = "get_mission_log,armada_submit_verdict",
                Submits = StageSubmissionKindEnum.Verdict,
                Recovery = RecoveryDutyKindEnum.Review,
                Template = "employee.judge",
                Verifies = true,
                ReviewsOrPlans = true,
                EndsWithCompletionLine = false,
                ReadsByReference = true,
                HasFileLimit = false
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Record,
                EmployeeName = "Recorder",
                ContractSha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                RoleSummarySha256 = "06d19228fcc3f49a515883ce03ea011744b3f5cce6d51650f0b4eb069d0c0f3b",
                FallbackPromptSha256 = "d3c2364d395403de80ff4cdfe4ac34e4ca2dc7a83f6e5f88eebc99db489a6b4a",
                OwnTools = "voyage_status,get_mission_log,create_memory,update_memory,delete_memory",
                Recovery = RecoveryDutyKindEnum.Planning,
                Template = "employee.recorder",
                ReviewsOrPlans = true,
                EndsWithCompletionLine = false
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Manage,
                EmployeeName = "Manager",
                RunsAsTurn = true,
                FallbackPromptSha256 = "9b1828e425bbc3e5facc3fa940745c1df6245e2f571a948cc3fa0e5a8c3131a1",
                OwnTools = "assign_work,get_agent_task,act_for_team,request_authority,answer_escalation,decide_dispute"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Converse,
                EmployeeName = "Chief Executive",
                RunsAsTurn = true,
                FallbackPromptSha256 = "8ec3272ed719a4134681ea27244abc84d10517b64f87434d68dbb1e278e271d5"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Research,
                EmployeeName = "Researcher",
                ContractSha256 = "3a5ce87207cbec103b38108f3885b8c83577c80678f9b7dc533651b19d04ef5e",
                RoleSummarySha256 = "c1090ad914d40baa039788977bc7ce4a162a0ff4ebf8976f19d4db464fb0d83a",
                FallbackPromptSha256 = "643f81800b21cf460bfe555cb931eccd700206cf85409c7385f0838b28e0d684",
                OwnTools = "armada_submit_report",
                Submits = StageSubmissionKindEnum.Report,
                Template = "employee.researcher",
                Workspaces = "Scratch,None,Dock"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Triage,
                EmployeeName = "Triager",
                ContractSha256 = "811c0bd4195b654648fadba82d585f154e5deec950ff44b155b2ac0d3995f2a0",
                RoleSummarySha256 = "be832fd06dab9c9d7f81ae3428d6d0dac78654ba03b4b1bf54a941a7cb98937e",
                FallbackPromptSha256 = "29fdf3f5b059bbee38a14311062e709894d02856c21539f75a2fb2b089ac9039",
                OwnTools = "armada_submit_triage",
                Submits = StageSubmissionKindEnum.Triage,
                Template = "employee.triager",
                Workspaces = "None,Scratch"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Release,
                Recovery = RecoveryDutyKindEnum.Release,
                EmployeeName = "Release Engineer",
                ContractSha256 = "b8c39e5dc9222e4e465399841436cde56edd4ce1640232fff19c499a62c813e0",
                RoleSummarySha256 = "45a68c74c7b9dd15a72d4f14f3e550e4809b3db63a1da6e35ce38ca97d876c70",
                FallbackPromptSha256 = "db8f2defe89df595d6eb96c1b63c6440993f8718987f5221a53b068ee0dcaa83",
                OwnTools = "claim_publish_intent,check_published,publish_package,propose_version,armada_submit_release",
                Submits = StageSubmissionKindEnum.Release,
                ReviewsOrPlans = true,
                Template = "employee.release_engineer",
                Workspaces = "Scratch,Dock"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Operate,
                Recovery = RecoveryDutyKindEnum.Operate,
                EmployeeName = "DevOps Engineer",
                ContractSha256 = "e6b7ad8e8be007b44b89eb19b59fc96cebb733fc8ca064558d16a1f29aa75532",
                RoleSummarySha256 = "97e66f65eb104e60c5d13588d1261a21a5f88a63558d638ef6ab5c42c04d7715",
                FallbackPromptSha256 = "210a7bb110823e99741f54ab958611290268caccd85efd2b6278fcc552b033ad",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Sections = "Commands Run|Outcome|Verification|Residual Risks",
                ReviewsOrPlans = true,
                Template = "employee.devops_engineer",
                TemplateOfName = "employee.dev_ops_engineer",
                Workspaces = "Dock,Scratch"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.SecurityReview,
                Recovery = RecoveryDutyKindEnum.Review,
                EmployeeName = "Security Engineer",
                ContractSha256 = "29babef9a014879ea625b8507d23e48dfb5260ae2b9fe252861aa33423ca369e",
                RoleSummarySha256 = "e5c6ed7f193cb860aebc714afbe018a8c7571e15acf0117ae68d4317d8bc532f",
                FallbackPromptSha256 = "53010eb3086be7a9572be0084d4cea0d5ae8ecdd79883227924a0b849d6cf994",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Sections = "Findings|Exploit Paths|Recommended Fixes|Residual Risks",
                ReviewsOrPlans = true,
                ReadsByReference = true,
                Template = "employee.security_engineer"
            },
            new DutyExpectation
            {
                Duty = DutyEnum.Document,
                EmployeeName = "Technical Writer",
                ImpliedByName = DutyEnum.Record,
                ContractSha256 = "952849ddfbf87c3b82e460d3a00fa50207d8dab9eea1fc53747376aeeaeb8533",
                RoleSummarySha256 = "0df69ece691397e66f5b95b2123e845f9cd2e24f0cc1ebad60f4427cc586dbbf",
                FallbackPromptSha256 = "a6656302cb0906849564d8cfe847fba7094c723cc9876a82f5b98ea5694bb2f9",
                OwnTools = "armada_submit_result",
                Submits = StageSubmissionKindEnum.Result,
                Sections = "Documents Changed|Accuracy Checks|Residual Gaps",
                ProvenByRepository = true,
                ReadsByReference = true,
                Template = "employee.documentation_writer",
                TemplateOfName = "employee.technical_writer"
            }
        };

        #endregion

        #region Private-Methods

        private static string Sha256(string text)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.DutyCatalog",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (System.Threading.CancellationToken _) => body());
        }

        #endregion
    }
}
