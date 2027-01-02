namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for the <see cref="PromptTemplateService"/>: seeding built-in defaults, resolving
    /// database and embedded-fallback templates, embedded content guarantees for mission rules and
    /// review employees, placeholder rendering, reset-to-default, and listing (all and by category).
    /// Each case builds a fresh SQLite store.
    /// </summary>
    public sealed class PromptTemplateServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.PromptTemplateService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Prompt Template Service suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("launch_prompt_is_removed_unless_edited", "Seeding deletes an untouched agent.launch_prompt row and keeps an edited one as a custom template", TestTags.Positive, async () =>
            {
                foreach (string content in new[] { "Mission: {MissionTitle}\n\n{MissionDescription}", "Mine: {MissionTitle}" })
                {
                    using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                    {
                        PromptTemplate stored = new PromptTemplate("agent.launch_prompt", content);
                        stored.TenantId = Armada.Core.Constants.DefaultTenantId;
                        stored.Category = "agent";
                        stored.IsBuiltIn = true;
                        await testDb.Driver.PromptTemplates.CreateAsync(stored).ConfigureAwait(false);

                        await new PromptTemplateService(testDb.Driver, LocalLogging.Create(true)).SeedDefaultsAsync().ConfigureAwait(false);

                        PromptTemplate? after = await testDb.Driver.PromptTemplates.ReadByNameAsync("agent.launch_prompt").ConfigureAwait(false);
                        if (!content.StartsWith("Mine", StringComparison.Ordinal))
                        {
                            AssertNull(after, "an untouched row is deleted");
                            continue;
                        }

                        AssertNotNull(after, "an edited row is kept");
                        AssertEqual(content, after!.Content, "content");
                        AssertFalse(after.IsBuiltIn, "no longer built in");
                    }
                }
            }));

            cases.Add(CaseAsync("seed_defaults_creates_all_built_in_templates", "Seed defaults creates all built-in templates", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    List<PromptTemplate> templates = await service.ListAsync().ConfigureAwait(false);
                    AssertTrue(templates.Count >= 13, "Expected at least 13 built-in templates, got " + templates.Count);

                    // Verify some known template names exist
                    List<string> names = templates.Select(t => t.Name).ToList();
                    AssertTrue(names.Contains("mission.rules"), "Should contain mission.rules");
                    AssertFalse(names.Contains("agent.launch_prompt"), "2.0.0 removed agent.launch_prompt");
                    AssertTrue(names.Contains("employee.worker"), "Should contain employee.worker");
                    AssertTrue(names.Contains("employee.architect"), "Should contain employee.architect");
                    AssertTrue(names.Contains("employee.product_manager"), "Should contain employee.product_manager");
                    AssertTrue(names.Contains("employee.usability_engineer"), "Should contain employee.usability_engineer");
                    AssertTrue(names.Contains("employee.judge"), "Should contain employee.judge");
                    PromptTemplate worker = templates.Find(t => t.Name == "employee.worker")!;
                    worker.Content = EmployeePromptImprovements.Briefs[worker.Name];
                    await testDb.Driver.PromptTemplates.UpdateAsync(worker).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    worker = (await testDb.Driver.PromptTemplates.ReadByNameAsync(worker.Name).ConfigureAwait(false))!;
                    AssertContains("Print progress before long commands", worker.Content, "previous shipped defaults are upgraded");
                    worker.Content = "Operator custom guidance";
                    await testDb.Driver.PromptTemplates.UpdateAsync(worker).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    AssertEqual(worker.Content, (await testDb.Driver.PromptTemplates.ReadByNameAsync(worker.Name).ConfigureAwait(false))!.Content, "custom employee overrides survive");
                }
            }));

            cases.Add(CaseAsync("upgrade_partial_success_guidance_preserves_custom_edits", "Untouched earlier context guidance upgrades to the current text that requires complete work; an edited copy is kept", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                LoggingModule logging = LocalLogging.Create();
                PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                await service.SeedDefaultsAsync().ConfigureAwait(false);
                PromptTemplate template = (await testDb.Driver.PromptTemplates.ReadByNameAsync("mission.context_conservation").ConfigureAwait(false))!;
                const string newRule = "5. **Complete the assigned scope.** Work incrementally and validate relevant changes. If a real blocker prevents completion, preserve your work and report the blocker explicitly. Never emit a success marker or claim completion for partial work.\n";
                const string oldRule = "5. **If the mission scope feels too large** (more than 8 files, or files with 500+ lines to read), commit what you have, report progress, and exit with code 0. Partial progress is better than crashing.\n";
                AssertEqual(MissionSectionDefaults.ContextConservation, template.Content, "seeded with the current text");
                AssertContains("Never claim completion for partial work", template.Content);
                string previous = MissionSectionDefaults.PreviousContextConservation;
                AssertContains(newRule, previous, "the 1.6 text requires complete work");
                foreach (string shipped in new[] { previous, previous.Replace(newRule, oldRule) })
                {
                    template.Content = shipped;
                    await testDb.Driver.PromptTemplates.UpdateAsync(template).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    template = (await testDb.Driver.PromptTemplates.ReadByNameAsync(template.Name).ConfigureAwait(false))!;
                    AssertEqual(MissionSectionDefaults.ContextConservation, template.Content, "an untouched earlier default upgrades");
                }
                template.Content = previous.Replace(newRule, oldRule) + "Operator customization";
                await testDb.Driver.PromptTemplates.UpdateAsync(template).ConfigureAwait(false);
                await service.SeedDefaultsAsync().ConfigureAwait(false);
                AssertContains("Operator customization", (await testDb.Driver.PromptTemplates.ReadByNameAsync(template.Name).ConfigureAwait(false))!.Content);
                AssertContains(oldRule, (await testDb.Driver.PromptTemplates.ReadByNameAsync(template.Name).ConfigureAwait(false))!.Content);
            }));

            cases.Add(CaseAsync("concise_sections_upgrade_untouched_copies", "The 1.6 rules, progress signals and model context updates upgrade to the shorter 1.7.0 text when untouched; edited copies are kept", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                LoggingModule logging = LocalLogging.Create();
                PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                await service.SeedDefaultsAsync().ConfigureAwait(false);
                Dictionary<string, string[]> sections = new Dictionary<string, string[]>
                {
                    ["mission.rules"] = new[] { MissionSectionDefaults.PreviousRules, MissionSectionDefaults.Rules },
                    ["mission.progress_signals"] = new[] { MissionSectionDefaults.PreviousProgressSignals, MissionSectionDefaults.ProgressSignals },
                    ["mission.model_context_updates"] = new[] { MissionSectionDefaults.PreviousModelContextUpdates, MissionSectionDefaults.ModelContextUpdates }
                };
                foreach (KeyValuePair<string, string[]> section in sections)
                {
                    AssertTrue(section.Value[1].Length < section.Value[0].Length, section.Key + " is shorter");
                    PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(section.Key).ConfigureAwait(false))!;
                    AssertEqual(section.Value[1], row.Content, section.Key + " seeded with the current text");
                    row.Content = section.Value[0];
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(section.Key).ConfigureAwait(false))!;
                    AssertEqual(section.Value[1], row.Content, section.Key + " untouched 1.6 copy upgrades");
                    row.Content = section.Value[0] + "Operator customization\n";
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(section.Key).ConfigureAwait(false))!;
                    AssertEqual(section.Value[0] + "Operator customization\n", row.Content, section.Key + " edited copy kept");
                }
            }));

            cases.Add(CaseAsync("upgrade_progress_signals_adds_blocked_line_preserves_custom_edits", "An untouched built-in progress_signals template gains the blocked outcome line; an edited one is kept", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                LoggingModule logging = LocalLogging.Create();
                PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                await service.SeedDefaultsAsync().ConfigureAwait(false);
                PromptTemplate template = (await testDb.Driver.PromptTemplates.ReadByNameAsync("mission.progress_signals").ConfigureAwait(false))!;
                AssertContains(CaptainBlockedContract.SignalLine, template.Content, "seeded with the blocked line");
                AssertFalse(template.Content.Contains(StageOutputContract.ResultMarker, StringComparison.Ordinal), "result lines live in the output contract");
                string current = template.Content;
                string withContract = EmployeePromptImprovements.PreviousTemplates["mission.progress_signals.v1"];
                foreach (string previous in new[] { withContract, withContract.Replace(CaptainBlockedContract.PreviousSignalLine, String.Empty), current.Replace(CaptainBlockedContract.SignalLine, CaptainBlockedContract.SignalLineBefore20) })
                {
                    template.Content = previous;
                    await testDb.Driver.PromptTemplates.UpdateAsync(template).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    template = (await testDb.Driver.PromptTemplates.ReadByNameAsync(template.Name).ConfigureAwait(false))!;
                    AssertEqual(current, template.Content, "the previous shipped default is upgraded");
                }
                AssertContains(CaptainBlockedContract.PreviousSignalLine, withContract, "the line is written as it was shipped");
                template.Content = template.Content.Replace(CaptainBlockedContract.SignalLine, String.Empty) + "Operator customization";
                await testDb.Driver.PromptTemplates.UpdateAsync(template).ConfigureAwait(false);
                await service.SeedDefaultsAsync().ConfigureAwait(false);
                string kept = (await testDb.Driver.PromptTemplates.ReadByNameAsync(template.Name).ConfigureAwait(false))!.Content;
                AssertContains("Operator customization", kept);
                AssertFalse(kept.Contains(CaptainBlockedContract.SignalLine, StringComparison.Ordinal), "an edited template is not changed");
            }));

            cases.Add(CaseAsync("resolve_returns_database_template_when_exists", "Resolve returns database template when exists", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    PromptTemplate? resolved = await service.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertNotNull(resolved, "Resolved template should not be null");
                    AssertEqual("mission.rules", resolved!.Name, "Template name");
                    AssertTrue(resolved.Content.Contains("## Rules"), "Content should contain '## Rules'");
                }
            }));

            cases.Add(CaseAsync("resolve_falls_back_to_embedded_default", "Resolve falls back to embedded default", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    // Do NOT seed -- the database is empty, so resolve should fall back to embedded defaults
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);

                    PromptTemplate? resolved = await service.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertNotNull(resolved, "Resolved template should not be null even without seeding");
                    AssertEqual("mission.rules", resolved!.Name, "Template name");
                    AssertTrue(resolved.Content.Length > 0, "Content should not be empty");
                }
            }));

            cases.Add(CaseAsync("mission_rules_embedded_default_constrains_file_scope", "Mission rules embedded default constrains file scope", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);

                    PromptTemplate? resolved = await service.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertNotNull(resolved, "Resolved template should not be null");
                    AssertContains("within the mission scope and listed files", resolved!.Content, "Mission rules should explicitly constrain scope to the assigned files");
                    AssertContains("Report a needed out-of-scope change in your result instead of making it", resolved.Content, "Mission rules should tell agents to report needed out-of-scope changes instead of freelancing");
                }
            }));

            cases.Add(CaseAsync("judge_and_test_engineer_embedded_defaults_require_structured_risk_aware_review", "Judge and test engineer embedded defaults require structured risk-aware review", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);

                    PromptTemplate? judge = await service.ResolveAsync("employee.judge").ConfigureAwait(false);
                    AssertNotNull(judge, "Judge template should resolve");
                    string judgeContract = StageOutputContract.For(DutyEnum.Judge);
                    AssertFalse(judge!.Content.Contains("[ARMADA:", StringComparison.Ordinal), "Judge template leaves the verdict to the output contract");
                    AssertContains("## Correctness", judgeContract, "Judge contract should require a Correctness lens section");
                    AssertContains("## Blast Radius", judgeContract, "Judge contract should require a Blast Radius lens section");
                    AssertContains("## Source Fidelity", judgeContract, "Judge contract should require a Source Fidelity lens section");
                    AssertContains("## Affected Case", judgeContract, "Judge contract should require a concrete affected case to block");

                    PromptTemplate? testEngineer = await service.ResolveAsync("employee.test_engineer").ConfigureAwait(false);
                    AssertNotNull(testEngineer, "Test engineer template should resolve");
                    AssertContains("negative or edge-path test", testEngineer!.Content, "Test engineer template should require negative-path coverage");
                    AssertContains("## Coverage Added", StageOutputContract.For(DutyEnum.Test), "Test engineer contract should request a coverage summary section");
                    AssertContains("residual risk", testEngineer.Content, "Test engineer template should require residual risk notes");

                    PromptTemplate? productManager = await service.ResolveAsync("employee.product_manager").ConfigureAwait(false);
                    AssertNotNull(productManager, "Product manager template should resolve");
                    AssertContains("## Product Vision", StageOutputContract.For(DutyEnum.Specify), "Product manager contract should require a Product Vision section");
                    AssertContains("## Future Readiness", StageOutputContract.For(DutyEnum.Specify), "Product manager contract should require a Future Readiness section");

                    PromptTemplate? usabilityEngineer = await service.ResolveAsync("employee.usability_engineer").ConfigureAwait(false);
                    AssertNotNull(usabilityEngineer, "Usability engineer template should resolve");
                    AssertContains("## Usability", StageOutputContract.For(DutyEnum.ReviewUsability), "Usability engineer contract should require a Usability section");
                    AssertContains("## Consistency", StageOutputContract.For(DutyEnum.ReviewUsability), "Usability engineer contract should require a Consistency section");
                }
            }));

            cases.Add(CaseAsync("render_substitutes_placeholders", "Render substitutes placeholders", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    Dictionary<string, string> parameters = new Dictionary<string, string>
                    {
                        { "MissionTitle", "Test" },
                        { "MissionDescription", "A test mission description." }
                    };
                    await testDb.Driver.PromptTemplates.CreateAsync(new PromptTemplate("unit.render", "Mission: {MissionTitle}\n\n{MissionDescription}")).ConfigureAwait(false);

                    string rendered = await service.RenderAsync("unit.render", parameters).ConfigureAwait(false);
                    AssertContains("Test", rendered, "Rendered output should contain substituted MissionTitle");
                    AssertContains("A test mission description.", rendered, "Rendered output should contain substituted MissionDescription");
                }
            }));

            cases.Add(CaseAsync("reset_to_default_restores_original_content", "Reset to default restores original content", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    // Read the original content
                    PromptTemplate? original = await service.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertNotNull(original, "Original template should not be null");
                    string originalContent = original!.Content;

                    // Modify the template content in the database
                    original.Content = "MODIFIED CONTENT";
                    await testDb.Driver.PromptTemplates.UpdateAsync(original).ConfigureAwait(false);

                    // Verify modification took effect
                    PromptTemplate? modified = await service.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertEqual("MODIFIED CONTENT", modified!.Content, "Content should be modified");

                    // Reset to default
                    PromptTemplate? reset = await service.ResetToDefaultAsync("mission.rules").ConfigureAwait(false);
                    AssertNotNull(reset, "Reset template should not be null");
                    AssertEqual(originalContent, reset!.Content, "Content should be restored to original");
                }
            }));

            cases.Add(CaseAsync("list_returns_all_templates", "List returns all templates", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    List<PromptTemplate> templates = await service.ListAsync().ConfigureAwait(false);
                    AssertTrue(templates.Count >= 13, "Expected at least 13 templates, got " + templates.Count);
                }
            }));

            cases.Add(CaseAsync("list_by_category_filters_correctly", "List by category filters correctly", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = LocalLogging.Create();

                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, logging);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);

                    List<PromptTemplate> employeeTemplates = await service.ListAsync("employee").ConfigureAwait(false);
                    AssertTrue(employeeTemplates.Count > 0, "Should have at least one employee template");

                    foreach (PromptTemplate template in employeeTemplates)
                    {
                        AssertEqual("employee", template.Category, "Category for template " + template.Name);
                    }
                }
            }));

            cases.Add(CaseAsync("ask_system_scope_guidance_and_upgrade", "executive.system carries conversation-scope guidance and an untouched previous built-in is upgraded", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create(true);
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    PromptTemplate? row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("## Conversation scope", row!.Content, "new installs get the scope guidance");

                    string previous = PromptTemplateService._AskSystemPreviousDefault;
                    AssertFalse(previous.Contains("## Conversation scope"), "previous default lacks the guidance");
                    row.Content = previous;
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("## Conversation scope", row!.Content, "untouched previous built-in upgraded");

                    row.Content = "My own Ask prompt.";
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertEqual("My own Ask prompt.", row!.Content, "operator edit kept");
                }
            }));

            cases.Add(CaseAsync("ask_system_blackbox_guidance_and_upgrade", "executive.system carries the black box section (plan 10.2); an untouched previous built-in is upgraded, and an operator edit is kept as written", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create(true);
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    PromptTemplate? row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains(Armada.Core.Services.Ask.AskBlackBoxGuidance.Section, row!.Content, "new installs get the black box section");
                    foreach (string heading in Armada.Core.Services.Ask.AskBlackBoxGuidance.AnswerHeadings) AssertContains(heading, row.Content, "answer heading " + heading);
                    AssertContains("get_blackbox", row.Content);
                    AssertContains("read_blackbox_object", row.Content);
                    AssertContains("CaptureMode=Sweeper", row.Content);
                    AssertContains("FailureReason", row.Content);
                    AssertContains("annotate_blackbox", row.Content);
                    AssertFalse(row.Content.Contains('\u2014'), "no em-dashes in the prompt");

                    string recap = PromptTemplateService._AskSystemRecapDefault;
                    AssertFalse(recap.Contains(Armada.Core.Services.Ask.AskBlackBoxGuidance.Heading), "the previous default lacks the section");
                    row.Content = recap;
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains(Armada.Core.Services.Ask.AskBlackBoxGuidance.Heading, row!.Content, "untouched previous built-in upgraded");
                    AssertEqual(1, CountOf(row.Content, Armada.Core.Services.Ask.AskBlackBoxGuidance.Heading), "the section appears once");

                    row.Content = "My own Ask prompt.";
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    row = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertEqual("My own Ask prompt.", row!.Content, "operator edit kept (the turn prompt appends the section instead)");
                }
            }));

            cases.Add(CaseAsync("decision_guidance_and_upgrade", "executive.system and mission.rules tell captains to choose sensible defaults instead of asking; untouched earlier built-ins are upgraded and operator edits kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create(true);
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);

                    PromptTemplate? ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    PromptTemplate? rules = await testDb.Driver.PromptTemplates.ReadByNameAsync("mission.rules").ConfigureAwait(false);
                    AssertContains("## Making decisions", ask!.Content, "new installs: Ask decides low-stakes choices");
                    AssertContains("dotnet --list-sdks", ask.Content, "the multi-target example");
                    AssertContains("You cannot ask the operator questions during a mission", rules!.Content, "new installs: missions decide");

                    string askScope = PromptTemplateService._AskSystemScopeDefault;
                    string rulesLegacy = MissionSectionDefaults.PreviousRules;
                    AssertFalse(askScope.Contains("## Making decisions"), "the earlier Ask default lacks the guidance");

                    ask.Content = askScope;
                    rules.Content = rulesLegacy;
                    await testDb.Driver.PromptTemplates.UpdateAsync(ask).ConfigureAwait(false);
                    await testDb.Driver.PromptTemplates.UpdateAsync(rules).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    rules = await testDb.Driver.PromptTemplates.ReadByNameAsync("mission.rules").ConfigureAwait(false);
                    AssertContains("## Making decisions", ask!.Content, "untouched earlier Ask built-in upgraded");
                    AssertEqual(PromptTemplateService.MissionRulesDefault, rules!.Content, "untouched earlier rules built-in upgraded");

                    rules.Content = rulesLegacy + "- Always ask before choosing a framework\n";
                    await testDb.Driver.PromptTemplates.UpdateAsync(rules).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    rules = await testDb.Driver.PromptTemplates.ReadByNameAsync("mission.rules").ConfigureAwait(false);
                    AssertEqual(rulesLegacy + "- Always ask before choosing a framework\n", rules!.Content, "operator edit kept");
                    PromptTemplate? resolved = await templates.ResolveAsync("mission.rules").ConfigureAwait(false);
                    AssertEqual(rules.Content, resolved!.Content, "the stored template is what prompts use");
                }
            }));

            cases.Add(CaseAsync("ask_system_dispatch_guidance_and_upgrade", "executive.system tells the captain to favor dispatching missions over doing work directly; an untouched earlier built-in is upgraded and operator edits kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);

                    PromptTemplate? ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("## Prefer dispatching work", ask!.Content, "new installs favor dispatch");
                    AssertFalse(ask.Content.Contains("or dispatch work unless the operator explicitly asks"), "the old dispatch restriction is gone");

                    string decisions = PromptTemplateService._AskSystemDecisionsDefault;
                    AssertFalse(decisions.Contains("## Prefer dispatching work"), "the earlier default lacks the guidance");

                    ask.Content = decisions;
                    await testDb.Driver.PromptTemplates.UpdateAsync(ask).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("## Prefer dispatching work", ask!.Content, "untouched earlier built-in upgraded");

                    ask.Content = decisions + "- Operator note\n";
                    await testDb.Driver.PromptTemplates.UpdateAsync(ask).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertEqual(decisions + "- Operator note\n", ask!.Content, "operator edit kept");
                }
            }));

            cases.Add(CaseAsync("ask_user_guidance_and_upgrade", "executive.system tells the executive to ask with ask_user; every untouched earlier built-in is upgraded to it, and operator edits are kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    string[] earlier =
                    {
                        PromptTemplateService._AskSystemDecisionsDefault, PromptTemplateService._AskSystemDispatchDefault, PromptTemplateService._AskSystemRecapDefault,
                        PromptTemplateService.AskSystemLastDefault, PromptTemplateService.ExecutiveSystemBeforeQuestions
                    };
                    AssertEqual(earlier.Length, earlier.Distinct(StringComparer.Ordinal).Count());
                    foreach (string old in earlier)
                    {
                        AssertContains("Then ask one short question", old);
                        AssertFalse(old.Contains("ask_user", StringComparison.Ordinal), "a shipped text is a fingerprint and never changes");
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        row.Content = old;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(PromptTemplateService.ExecutiveSystemDefault, row.Content, "untouched earlier built-in upgraded");
                        AssertContains("call ask_user", row.Content);

                        row.Content = old + "- Operator note\n";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(old + "- Operator note\n", row.Content, "operator edit kept");
                    }
                }
            }));

            cases.Add(CaseAsync("worker_guidance_and_upgrade", "executive.system tells the executive to choose who does the work; the default of before is upgraded, and operator edits are kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    string section = Armada.Core.Services.Ask.ChooseWorkerGuidance.Section;
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                    AssertEqual(1, CountOf(row.Content, section), "new installs get the section once");
                    foreach (string term in new[] { "Decide what kind of work", "duty or employee on every dispatch", "find_employees", "Operate builds images, deploys and runs scripts", "changes no code to the Software Engineer", "Split mixed work", "versioned release as a release", "Assigned", "RoutingAdvice" })
                        AssertContains(term, section);
                    AssertTrue(section.All(c => c < 128), "plain ASCII");
                    AssertTrue(section.Length <= 600, "every turn pays for it: " + section.Length + " characters");

                    string old = PromptTemplateService.ExecutiveSystemBeforeWorkers;
                    AssertFalse(Armada.Core.Services.Ask.ChooseWorkerGuidance.IsPresent(old));
                    // The text that shipped before the section. An untouched template is known by it, so it never changes.
                    AssertEqual("001F63A52C2964F4D8D7C14568020FE0A71B721F3D887ABD9F76A7BAB8271E54", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(old))));
                    foreach (string stored in new[] { old, old + "- Operator note\n" })
                    {
                        row.Content = stored;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(stored == old ? PromptTemplateService.ExecutiveSystemDefault : stored, row.Content, "the untouched default is upgraded, an operator edit is kept");
                    }
                }
            }));

            cases.Add(CaseAsync("one_question_guidance_and_upgrade", "executive.system tells an executive without ask_user to ask one question and wait; the default of before is upgraded, and operator edits are kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    const string before = "Without ask_user in this session, write a numbered list.";
                    const string rule = "Without ask_user in this session, ask one question as text, with its options as a numbered list, then end your turn. Ask the next one after the answer.";
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                    AssertEqual(1, CountOf(row.Content, rule), "new installs get the rule once");
                    AssertFalse(row.Content.Contains(before, StringComparison.Ordinal), "the old wording is gone");
                    AssertTrue(row.Content.All(c => c < 128), "plain ASCII");

                    string old = PromptTemplateService.ExecutiveSystemBeforeOneQuestion;
                    AssertEqual(1, CountOf(old, before));
                    // The text that shipped before the rule. An untouched template is known by it, so it never changes.
                    AssertEqual("88CED46E21BA7AAFA7AAD252F29EE44F3945048E046B0CD1E6A572581B58C611", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(old))));
                    foreach (string stored in new[] { old, old + "- Operator note\n", old.Replace(before, "Without ask_user, ask in a table.", StringComparison.Ordinal) })
                    {
                        row.Content = stored;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(stored == old ? PromptTemplateService.ExecutiveSystemDefault : stored, row.Content, "the untouched default is upgraded, an operator edit is kept");
                    }
                }
            }));

            cases.Add(CaseAsync("one_question_upgrade_leaves_other_rows", "The upgrade to the one-question rule runs once, and never touches an operator's own executive.system or a near copy of the old default", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    string old = PromptTemplateService.ExecutiveSystemBeforeOneQuestion;
                    DateTime written = default;

                    async Task<PromptTemplate> SeedOverAsync(string content, bool builtIn)
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        row.Content = content;
                        row.IsBuiltIn = builtIn;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(content, row.Content, "the fixture is stored");
                        AssertEqual(builtIn, row.IsBuiltIn, "the fixture is stored");
                        written = row.LastUpdateUtc;
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        return (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                    }

                    PromptTemplate upgraded = await SeedOverAsync(old, true).ConfigureAwait(false);
                    AssertEqual(PromptTemplateService.ExecutiveSystemDefault, upgraded.Content);
                    AssertTrue(upgraded.LastUpdateUtc > written, "an upgrade is a write, so the times below can tell one");

                    PromptTemplate own = await SeedOverAsync(old, false).ConfigureAwait(false);
                    AssertEqual(old, own.Content, "a template that is not built in is the operator's");
                    AssertEqual(written, own.LastUpdateUtc, "not written again");

                    foreach (string kept in new[] { PromptTemplateService.ExecutiveSystemDefault, old.ToUpperInvariant(), "Operator: " + old, old.Substring(0, old.Length - 2), "Our own prompt." })
                    {
                        PromptTemplate row = await SeedOverAsync(kept, true).ConfigureAwait(false);
                        AssertEqual(kept, row.Content, "kept");
                        AssertEqual(written, row.LastUpdateUtc, "not written again");
                    }

                    PromptTemplate? reset = await templates.ResetToDefaultAsync("executive.system").ConfigureAwait(false);
                    AssertEqual(PromptTemplateService.ExecutiveSystemDefault, reset!.Content, "a reset gives an edited template the rule");
                }
            }));

            cases.Add(CaseAsync("dispatch_conflict_guidance_and_upgrade", "executive.system tells the executive to review active work and declare files before it dispatches; every earlier shipped default is upgraded, and operator edits are kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                    AssertEqual(1, CountOf(row.Content, Armada.Core.Services.Ask.DispatchConflictGuidance.Section), "new installs get the section once");
                    foreach (string term in new[] { "enumerate", "vesselId", "every person and conversation", "LandingFailed", "pending proposals", "mission_status", "Files expected to change", "ownedPaths", "shared docs", "CHANGELOG", "schedule around conflicts", "startFromMissionId", "in parallel only when", "overlapWarnings", "no proof", "Tell the person", "Never cancel" })
                        AssertContains(term, Armada.Core.Services.Ask.DispatchConflictGuidance.Section);
                    AssertTrue(Armada.Core.Services.Ask.DispatchConflictGuidance.Section.All(c => c < 128), "plain ASCII");

                    string[] earlier =
                    {
                        PromptTemplateService._AskSystemPreviousDefault, PromptTemplateService._AskSystemScopeDefault, PromptTemplateService._AskSystemDecisionsDefault,
                        PromptTemplateService._AskSystemDispatchDefault, PromptTemplateService._AskSystemRecapDefault, PromptTemplateService._AskSystemBlackBoxDefault,
                        PromptTemplateService._AskSystemOwnershipDefault, PromptTemplateService._AskSystemSplitDefault, PromptTemplateService.AskSystemLastDefault,
                        PromptTemplateService.ExecutiveSystemBeforeQuestions, PromptTemplateService.ExecutiveSystemBeforeConflicts
                    };
                    AssertEqual(earlier.Length, earlier.Distinct(StringComparer.Ordinal).Count());
                    // The text that shipped before the section. An untouched template is known by it, so it never changes.
                    AssertEqual("01E8CA6B2B405D7CFDB2BA38C0C23555CBA86CD8D5F81FACFA0EE9DA0EAB77FE", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(PromptTemplateService.ExecutiveSystemBeforeConflicts))));
                    foreach (string old in earlier)
                    {
                        AssertFalse(Armada.Core.Services.Ask.DispatchConflictGuidance.IsPresent(old), "a shipped text is a fingerprint and never changes");
                        row.Content = old;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(PromptTemplateService.ExecutiveSystemDefault, row.Content, "untouched earlier built-in upgraded");
                        AssertContains(Armada.Core.Services.Ask.DispatchConflictGuidance.Section, row.Content);

                        row.Content = old + "- Operator note\n";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await templates.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false))!;
                        AssertEqual(old + "- Operator note\n", row.Content, "operator edit kept");
                    }
                }
            }));

            cases.Add(CaseAsync("ask_system_completion_recap_and_upgrade", "executive.system tells the captain to recap what finished and what remains when work completes; an untouched dispatch-era built-in is upgraded", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);

                    PromptTemplate? ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("- When work completes, reiterate what was done", ask!.Content, "new installs recap completed work");

                    string dispatch = PromptTemplateService._AskSystemDispatchDefault;
                    AssertFalse(dispatch.Contains("When work completes"), "the earlier default lacks the guidance");

                    ask.Content = dispatch;
                    await testDb.Driver.PromptTemplates.UpdateAsync(ask).ConfigureAwait(false);
                    await templates.SeedDefaultsAsync().ConfigureAwait(false);
                    ask = await testDb.Driver.PromptTemplates.ReadByNameAsync("executive.system").ConfigureAwait(false);
                    AssertContains("- When work completes, reiterate what was done", ask!.Content, "untouched earlier built-in upgraded");
                }
            }));

            cases.Add(CaseAsync("employee_execution_upgrade_preserves_customization", "Untouched employee defaults upgrade once while operator edits and non-built-in templates remain unchanged", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    Dictionary<string, string> previous = service._PreviousEmployeeContents;
                    foreach (KeyValuePair<string, string> entry in previous)
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(entry.Key).ConfigureAwait(false))!;
                        row.Content = entry.Value;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    }
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (KeyValuePair<string, string> entry in previous)
                    {
                        PromptTemplate legacy = (await testDb.Driver.PromptTemplates.ReadByNameAsync(entry.Key).ConfigureAwait(false))!;
                        string recall = entry.Key == "employee.recorder" ? String.Empty
                            : PromptTemplateService._MemoryRecallGuidance;
                        legacy.Content = EmployeePromptImprovements.Apply(entry.Key, entry.Value + recall);
                        await testDb.Driver.PromptTemplates.UpdateAsync(legacy).ConfigureAwait(false);
                    }
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in previous.Keys)
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertContains(EmployeePromptImprovements.Marker, row.Content, name + " upgraded");
                        string upgraded = row.Content;
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(upgraded, row.Content, name + " upgrade is idempotent");
                        row.Content = upgraded + "\nOperator-specific instructions.";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(upgraded + "\nOperator-specific instructions.", row.Content, name + " operator customization preserved");
                        PromptTemplate reset = (await service.ResetToDefaultAsync(name).ConfigureAwait(false))!;
                        AssertContains(EmployeePromptImprovements.Marker, reset.Content, name + " reset uses improved default");
                    }
                    PromptTemplate worker = (await testDb.Driver.PromptTemplates.ReadByNameAsync("employee.worker").ConfigureAwait(false))!;
                    worker.Content = previous["employee.worker"];
                    worker.IsBuiltIn = false;
                    await testDb.Driver.PromptTemplates.UpdateAsync(worker).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    worker = (await testDb.Driver.PromptTemplates.ReadByNameAsync("employee.worker").ConfigureAwait(false))!;
                    AssertEqual(previous["employee.worker"], worker.Content, "non-built-in content not upgraded");
                }
            }));

            cases.Add(CaseAsync("bounded_slice_upgrade_preserves_operator_edits", "Prior brief defaults upgrade while custom briefs survive reseeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker", "employee.judge" })
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        row.Content = EmployeePromptImprovements.PreviousBriefs[name];
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " previous brief upgraded");
                        row.Content = EmployeePromptImprovements.PreviousBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(row.Content.EndsWith("Operator-specific instruction"), name + " custom brief preserved");
                    }
                }
            }));

            cases.Add(CaseAsync("evidence_contract_upgrade_preserves_operator_edits", "Prior brief defaults upgrade while custom briefs survive reseeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker", "employee.judge" })
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        row.Content = EmployeePromptImprovements.RecentBriefs[name];
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " previous brief upgraded");
                        row.Content = EmployeePromptImprovements.RecentBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(row.Content.EndsWith("Operator-specific instruction"), name + " custom brief preserved");
                    }
                }
            }));

            cases.Add(CaseAsync("scoped_decision_upgrade_preserves_operator_edits", "Prior brief defaults upgrade while custom briefs survive reseeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker", "employee.judge" })
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        row.Content = EmployeePromptImprovements.EvidenceBriefs[name];
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " previous brief upgraded");
                        row.Content = EmployeePromptImprovements.EvidenceBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(row.Content.EndsWith("Operator-specific instruction"), name + " custom brief preserved");
                    }
                }
            }));

            cases.Add(CaseAsync("finding_reconciliation_upgrade_preserves_operator_edits", "Prior brief defaults upgrade while custom briefs survive reseeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker", "employee.judge" })
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        row.Content = EmployeePromptImprovements.DecisionBriefs[name];
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " previous brief upgraded");
                        row.Content = EmployeePromptImprovements.DecisionBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(row.Content.EndsWith("Operator-specific instruction"), name + " custom brief preserved");
                    }
                }
            }));

            cases.Add(CaseAsync("decision_check_upgrade_preserves_operator_edits", "Prior brief defaults upgrade while custom briefs survive reseeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker", "employee.judge", "employee.test_engineer" })
                    {
                        PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        row.Content = EmployeePromptImprovements.ScopedBriefs[name];
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " previous brief upgraded");
                        row.Content = EmployeePromptImprovements.ScopedBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(row.Content.EndsWith("Operator-specific instruction"), name + " custom brief preserved");
                    }
                }
            }));

            cases.Add(CaseAsync("concurrency_brief_upgrade_preserves_operator_edits", "Untouched v6 briefs (as written or as a seeded install stored them) upgrade to the ownership briefs; edited ones are kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in new[] { "employee.architect", "employee.worker" })
                    {
                        foreach (string untouched in new[] { EmployeePromptImprovements.ConcurrencyBriefs[name], PromptTemplateService.ShippedEmployeeContent(name, EmployeePromptImprovements.ConcurrencyBriefs[name]) })
                        {
                            PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                            row.Content = untouched;
                            await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                            await service.SeedDefaultsAsync().ConfigureAwait(false);
                            row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                            AssertEqual(service.GetEmbeddedDefault(name), row.Content, name + " untouched v6 brief upgraded");
                        }
                        PromptTemplate edited = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        edited.Content = EmployeePromptImprovements.ConcurrencyBriefs[name] + "Operator-specific instruction";
                        await testDb.Driver.PromptTemplates.UpdateAsync(edited).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        edited = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertTrue(edited.Content.EndsWith("Operator-specific instruction"), name + " edited brief preserved");
                    }
                    foreach (PromptVariantEnum variant in new[] { PromptVariantEnum.Lean, PromptVariantEnum.Compact })
                    {
                        string variantName = MissionPromptBuilder.GetEmployeeVariantTemplateName("employee.architect", variant);
                        PromptTemplate stored = (await testDb.Driver.PromptTemplates.ReadByNameAsync(variantName).ConfigureAwait(false))!;
                        stored.Content = EmployeePromptVariants.GetPreviousContents("employee.architect", variant)[0];
                        await testDb.Driver.PromptTemplates.UpdateAsync(stored).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        stored = (await testDb.Driver.PromptTemplates.ReadByNameAsync(variantName).ConfigureAwait(false))!;
                        AssertEqual(service.GetEmbeddedDefault(variantName), stored.Content, variantName + " untouched previous variant upgraded");
                        AssertFalse(stored.Content.Contains("contractVersion", StringComparison.Ordinal), variantName + " leaves the plan format to the output contract");
                        stored.Content = EmployeePromptVariants.GetPreviousContents("employee.architect", variant)[0] + "\nKeep mine.";
                        await testDb.Driver.PromptTemplates.UpdateAsync(stored).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        stored = (await testDb.Driver.PromptTemplates.ReadByNameAsync(variantName).ConfigureAwait(false))!;
                        AssertTrue(stored.Content.EndsWith("Keep mine."), variantName + " edited variant kept");
                    }
                    string architect = service.GetEmbeddedDefault("employee.architect")!;
                    AssertFalse(architect.Contains("contractVersion", StringComparison.Ordinal), "the plan format lives in the output contract");
                    AssertContains("\"contractVersion\": 5", StageOutputContract.For(DutyEnum.Plan));
                    AssertContains("ownedPaths", architect);
                    AssertContains("{MaxParallelMissionsPerVoyage}", architect);
                    AssertFalse(architect.Contains("dependsOn"), "the v4 architect names parent, not dependsOn");
                    AssertContains("sibling missions may run alongside you", service.GetEmbeddedDefault("employee.worker")!);
                }
            }));

            cases.Add(CaseAsync("merge_conflict_avoidance_upgrade_and_placeholders", "The previous merge-conflict default upgrades to the ownership text and renders owned, concurrent and parent placeholders; an edited copy is kept", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    const string name = "mission.merge_conflict_avoidance";
                    PromptTemplate row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                    AssertEqual(MergeConflictPrompt.Default, row.Content, "seeded with the ownership text");
                    foreach (string shipped in new[] { MergeConflictPrompt.PreviousDefault })
                    {
                        row.Content = shipped;
                        await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                        await service.SeedDefaultsAsync().ConfigureAwait(false);
                        row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                        AssertEqual(MergeConflictPrompt.Default, row.Content, "an untouched earlier default upgrades");
                    }
                    row.Content = MergeConflictPrompt.PreviousDefault + "\nOur own rule.";
                    await testDb.Driver.PromptTemplates.UpdateAsync(row).ConfigureAwait(false);
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    row = (await testDb.Driver.PromptTemplates.ReadByNameAsync(name).ConfigureAwait(false))!;
                    AssertTrue(row.Content.EndsWith("Our own rule."), "an edited copy is kept");

                    string rendered = await service.RenderAsync(name, new Dictionary<string, string>
                    {
                        ["OwnedPaths"] = "`src/A.cs`", ["ConcurrentSiblingPaths"] = "\n   - `src/B.cs` (Sibling)", ["ParentSummary"] = "\n   Your parent mission finished.\n"
                    }).ConfigureAwait(false);
                    AssertContains("Our own rule.", rendered);
                    string current = MergeConflictPrompt.Default.Replace("{OwnedPaths}", "`src/A.cs`").Replace("{ConcurrentSiblingPaths}", "x").Replace("{ParentSummary}", "");
                    AssertContains("Change only your owned paths: `src/A.cs`", current);
                    AssertContains("stop and report a blocker", current);
                }
            }));

            cases.Add(CaseAsync("employee_guidance_rendered_for_limited_tools", "All employee briefs carry tool honesty; role-specific evidence and implementation contracts render without changing output protocols", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    PromptTemplateService service = new PromptTemplateService(testDb.Driver, LocalLogging.Create(true));
                    await service.SeedDefaultsAsync().ConfigureAwait(false);
                    foreach (string name in EmployeePromptImprovements.Additions.Keys)
                    {
                        string rendered = await service.RenderAsync(name, new Dictionary<string, string> { ["MissionDescription"] = "A bounded offline task", ["Diff"] = "a verified diff", ["PreviousStageOutput"] = "supplied evidence" }).ConfigureAwait(false);
                        AssertTrue(rendered.Length < 2400, name + " stays succinct");
                        AssertContains("Print progress before long commands; skip the full test suite when Armada runs post-stage checks.", rendered);
                        AssertContains("Report unavailable tools", rendered, name + " unavailable checks are explicit");
                        AssertContains("Never claim an inspection", rendered, name + " evidence honesty");
                        AssertFalse(rendered.Contains("{MissionDescription}"), name + " objective rendered");
                    }
                    string architect = service.GetEmbeddedDefault("employee.architect")!;
                    AssertContains("Each description must stand alone", architect, "self-contained fan-out description");
                    AssertContains("validationCommands", StageOutputContract.For(DutyEnum.Plan), "executable checks are part of the typed plan");
                    AssertContains("Exact commands", StageOutputContract.For(DutyEnum.Plan), "executable checks retain concrete commands");
                    AssertContains("armada-plan", StageOutputContract.For(DutyEnum.Plan), "plan protocol preserved");
                    AssertContains("Scope exclusions", architect, "bounded architect scope");
                    AssertContains("Invariants", architect, "shared invariants");
                    AssertContains("final integration slice", architect, "end-to-end acceptance");
                    string worker = service.GetEmbeddedDefault("employee.worker")!;
                    AssertContains("substantial redesign", worker, "worker returns design blockers");
                    AssertContains("each acceptance ID", worker, "criterion evidence handoff");
                    AssertContains("changed files", worker, "worker handoff");
                    AssertContains("precise blocker", worker, "bounded tier-up");
                    string product = service.GetEmbeddedDefault("employee.product_manager")!;
                    AssertContains("publication/access date", product, "dated research evidence");
                    AssertContains("stable identifiers", product, "measurable acceptance criteria");
                    string testEngineer = service.GetEmbeddedDefault("employee.test_engineer")!;
                    AssertContains("weaken/delete assertions", testEngineer, "production defect honesty");
                    AssertContains("named tests", testEngineer, "requirement mapping");
                    AssertContains("smallest corrective action", service.GetEmbeddedDefault("employee.judge")!, "actionable judge repair");
                    AssertContains("file/line references", service.GetEmbeddedDefault("employee.linter")!, "linter locations");
                    AssertFalse(worker.Contains("[ARMADA:", StringComparison.Ordinal), "the worker completion line lives in the output contract");
                    AssertContains("[ARMADA:RESULT] COMPLETE", StageOutputContract.For(DutyEnum.Build), "worker completion protocol preserved");
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Prompt Template Service",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        private static int CountOf(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0) { count++; index += value.Length; }
            return count;
        }

        #endregion
    }
}
