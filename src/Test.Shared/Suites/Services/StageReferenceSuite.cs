namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Reference files instead of packing the prompt (R17-5.6 to R17-5.9): every launch records its prompt size; Worker,
    /// Test Engineer and Judge stages whose captain can read files get the prior stage, its diff and the repository
    /// context as files under .armada/ (named with the diff stat, changed files and relevant tests); captains without file
    /// tools keep the packed prompt; .armada/ is never committed and never counts as work. The Test Engineer prompt on
    /// the discount-codes task is measured against the R17-0.3 baseline.
    /// </summary>
    public sealed class StageReferenceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.StageReferences";

        // R17-0.3: the 2026-12-02 run's Test Engineer prompts were 20,000 to 30,000 tokens; G5 asks for at least 50% less.
        private const long BaselineTestEngineerTokens = 20000;

        // A line only the Worker's diff body carries: a packed prompt pastes it, a reference prompt does not.
        private const string DiffBodyMarker = "def discount_for(self, subtotal_cents):";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "diff_stat", "A unified diff reads into per-file added and removed lines, new files and renames by their b-side path", DiffStatAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "relevant_tests", "Changed tests come first, then tracked tests named after a changed file; latest.py and contest.py are not tests", RelevantTestsAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "reference_by_runtime_capability", "Worker, Test Engineer and Judge use references when the captain reads files; an Architect, a captain without file tools and the setting off use the packed prompt", CapabilityAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "reference_rendering", "The reference handoff keeps findings, actions and checks, lists changes, tests and artifact paths, and pastes no diff", RenderingAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "test_engineer_prompt_on_discounts", "On the discount-codes task a Test Engineer reading files gets references, the artifacts are in .armada/ and git-excluded, the prompt size is recorded, and it is at most half the R17-0.3 baseline", DiscountsAsync, tags: new List<string> { TestTags.Reliability }),
                new TestCaseDescriptor(SuiteId, "no_file_tools_keeps_packed_prompt", "An API endpoint captain without tools gets the diff and context pasted, as 1.6.0", PackedAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "armada_directory_is_scratch", "Every path under .armada/ is scratch, so it never counts as work or blocks a landing", ScratchAsync, tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Reference files instead of packing the prompt (R17-5.6 to R17-5.9)", cases);
        }

        private static Task DiffStatAsync(CancellationToken ct)
        {
            string diff = "diff --git a/tally/orders.py b/tally/orders.py\nindex 1..2 100644\n--- a/tally/orders.py\n+++ b/tally/orders.py\n@@ -1,3 +1,4 @@\n a\n-b\n+c\n+d\n"
                + "diff --git a/tally/discounts.py b/tally/discounts.py\nnew file mode 100644\n--- /dev/null\n+++ b/tally/discounts.py\n@@ -0,0 +1,2 @@\n+x\n+y\n"
                + "diff --git a/old.py b/new.py\nsimilarity index 90%\nrename from old.py\nrename to new.py\n--- a/old.py\n+++ b/new.py\n@@ -1 +1 @@\n--- removed comment\n++++ added line\n";
            List<DiffStatEntry> stat = DiffStatReader.Read(diff);
            AssertEqual(3, stat.Count, "three files");
            AssertEqual("tally/orders.py", stat[0].Path, "first path");
            AssertEqual(2, stat[0].Added, "orders added");
            AssertEqual(1, stat[0].Removed, "orders removed");
            AssertEqual("tally/discounts.py", stat[1].Path, "new file");
            AssertEqual(2, stat[1].Added, "new file added");
            AssertEqual("new.py", stat[2].Path, "rename by its b-side");
            AssertEqual(1, stat[2].Added, "a hunk line starting +++ is content");
            AssertEqual(1, stat[2].Removed, "a hunk line starting --- is content");
            AssertEqual(0, DiffStatReader.Read(null).Count, "null diff");
            return Task.CompletedTask;
        }

        private static Task RelevantTestsAsync(CancellationToken ct)
        {
            foreach (string test in new[] { "tests/helpers.py", "tests/test_orders.py", "src/TallyTests.cs", "web/cart.spec.ts", "pkg/orders_test.go", "Armada.Tests/Foo.cs", "test_money.py" })
                AssertTrue(RelevantTestFinder.IsTestPath(test), test + " is a test path");
            foreach (string notTest in new[] { "tally/latest.py", "tally/contest.py", "src/Testing.md", "tally/orders.py", "" })
                AssertFalse(RelevantTestFinder.IsTestPath(notTest), notTest + " is not a test path");

            List<string> changed = new List<string> { "tally/discounts.py", "tally/orders.py", "tests/test_discounts.py" };
            List<string> tracked = new List<string> { "tally/orders.py", "tally/latest.py", "tests/test_money.py", "tests/test_orders.py", "tests/test_cli.py", "tests/helpers.py" };
            List<string> found = RelevantTestFinder.Find(changed, tracked);
            AssertEqual("tests/test_discounts.py", found.FirstOrDefault(), "the changed test comes first");
            AssertTrue(found.Contains("tests/test_orders.py"), "test named after orders.py: " + String.Join(", ", found));
            AssertFalse(found.Contains("tests/test_money.py"), "an unrelated test is left out");
            AssertFalse(found.Contains("tally/latest.py"), "a non-test is left out");
            AssertEqual(1, RelevantTestFinder.Find(changed, tracked, 1).Count, "the limit holds");
            return Task.CompletedTask;
        }

        private static Task CapabilityAsync(CancellationToken ct)
        {
            HandoffReader cli = HandoffReaderResolver.Resolve(new Captain("cc", AgentRuntimeEnum.ClaudeCode), null);
            foreach (string employee in new[] { LegacyPersonaDuties.Worker, LegacyPersonaDuties.TestEngineer, LegacyPersonaDuties.Judge })
                AssertTrue(MissionInstructionWriter.UsesReferences(DutyResolver.OfName(employee), cli, true), employee + " on a CLI captain uses references");
            AssertTrue(MissionInstructionWriter.UsesReferences(DutyResolver.OfNameOrBuild(null), cli, true), "no employee is a Worker");
            AssertFalse(MissionInstructionWriter.UsesReferences(DutyEnum.Plan, cli, true), "an Architect keeps the packed prompt");
            AssertFalse(MissionInstructionWriter.UsesReferences(DutyEnum.Test, cli, false), "the setting off restores 1.6.0");

            ModelEndpoint noTools = new ModelEndpoint { Name = "no-tools", Model = "m", InferenceOptions = new InferenceOptions { ToolsEnabled = false } };
            HandoffReader blind = HandoffReaderResolver.Resolve(new Captain("api", AgentRuntimeEnum.ApiEndpoint), noTools);
            AssertFalse(MissionInstructionWriter.UsesReferences(DutyEnum.Test, blind, true), "an API captain without tools keeps the packed prompt");
            ModelEndpoint tools = new ModelEndpoint { Name = "tools", Model = "m", InferenceOptions = new InferenceOptions { ToolsEnabled = true, ContextLength = 131072 } };
            AssertTrue(MissionInstructionWriter.UsesReferences(DutyEnum.Test, HandoffReaderResolver.Resolve(new Captain("api", AgentRuntimeEnum.ApiEndpoint), tools), true), "an API captain with file tools uses references");
            AssertTrue(MissionInstructionWriter.UsesReferences(DutyEnum.Judge, HandoffReaderResolver.Resolve(new Captain("mux", AgentRuntimeEnum.Mux), tools), true), "a Mux captain with file tools uses references");
            return Task.CompletedTask;
        }

        private static Task RenderingAsync(CancellationToken ct)
        {
            HandoffArtifact prior = new HandoffArtifact { MissionId = "msn_worker", EmployeeName = LegacyPersonaDuties.Worker, Verdict = "COMPLETE", Diff = WorkerDiffSample(), Output = new string('o', 20000) };
            prior.RequiredActions.Add("Cover the unknown-code path");
            prior.Findings.Add(new HandoffFinding { Number = 1, Severity = HandoffFindingSeverityEnum.Blocking, File = "tally/orders.py", Summary = "Tax is charged before the discount" });
            prior.Findings.Add(new HandoffFinding { Number = 2, Severity = HandoffFindingSeverityEnum.NonBlocking, Summary = "Resolved already", Resolved = true });
            HandoffArtifact plan = new HandoffArtifact { MissionId = "msn_arch", EmployeeName = LegacyPersonaDuties.Architect, Verdict = "PLANNED" };
            HandoffReference reference = new HandoffReference
            {
                Prior = prior,
                PriorPath = HandoffRenderer.FilePathFor(prior),
                DiffPath = DockArtifacts.DiffPathFor(prior),
                Earlier = new List<HandoffArtifact> { plan },
                EarlierPaths = new List<string> { HandoffRenderer.FilePathFor(plan) },
                RelevantTests = new List<string> { "tests/test_orders.py" }
            };

            HandoffRendering rendering = HandoffReferenceRenderer.Render(reference);
            string all = rendering.Combined();
            AssertContains("Cover the unknown-code path", all, "required action kept");
            AssertContains("Tax is charged before the discount", all, "open finding kept");
            AssertFalse(all.Contains("Resolved already", StringComparison.Ordinal), "a resolved finding is left out");
            AssertContains("2 file(s) changed", all, "diff stat");
            AssertContains("- tally/discounts.py (+", all, "changed file listed");
            AssertContains("- tests/test_orders.py", all, "relevant test listed");
            AssertContains(".armada/handoff/worker-msn_worker.md", all, "prior artifact path");
            AssertContains(".armada/handoff/worker-msn_worker.diff", all, "diff path");
            AssertContains(".armada/handoff/architect-msn_arch.md", all, "earlier stage path");
            AssertFalse(all.Contains(DiffBodyMarker, StringComparison.Ordinal), "no diff body pasted");
            AssertFalse(all.Contains("ooooo", StringComparison.Ordinal), "no stage output pasted");
            AssertEqual(1, rendering.Findings.Count, "one open finding for a rework brief");
            AssertEqual(HandoffPointerKindEnum.File, rendering.Pointer, "file pointer");
            AssertTrue(rendering.EstimatedTokens < 1000, "the reference handoff is small: " + rendering.EstimatedTokens);
            return Task.CompletedTask;
        }

        private static async Task DiscountsAsync(CancellationToken ct)
        {
            using (Harness h = await Harness.CreateAsync(ct))
            {
                Captain api = await h.ApiCaptainAsync(true, ct);
                Launch packed = await h.LaunchTestEngineerAsync(api, false, ct);
                Launch referenced = await h.LaunchTestEngineerAsync(api, true, ct);
                Captain cli = await h.CliCaptainAsync(ct);
                Launch cliPacked = await h.LaunchTestEngineerAsync(cli, false, ct);
                Launch cliReferenced = await h.LaunchTestEngineerAsync(cli, true, ct);

                Console.WriteLine("  Test Engineer prompt on existing-discounts (estimated tokens): API endpoint 128k with tools packed "
                    + packed.Tokens + ", by reference " + referenced.Tokens + "; Claude Code packed " + cliPacked.Tokens + ", by reference " + cliReferenced.Tokens
                    + "; R17-0.3 baseline " + BaselineTestEngineerTokens);

                AssertContains(DiffBodyMarker, packed.Text, "the packed prompt pastes the diff");
                foreach (Launch launch in new[] { referenced, cliReferenced })
                {
                    AssertFalse(launch.Text.Contains(DiffBodyMarker, StringComparison.Ordinal), "the reference prompt pastes no diff");
                    AssertFalse(launch.Text.Contains(Harness.ProjectContextMarker, StringComparison.Ordinal), "the project context is a file, not pasted");
                    AssertContains(".armada/context/project-context.md", launch.Text, "the project context is named");
                    AssertContains(".armada/context/style-guide.md", launch.Text, "the style guide is named");
                    AssertContains("tests/test_orders.py", launch.Text, "the relevant existing test is named");
                    AssertContains("tally/discounts.py (+", launch.Text, "the diff stat names the new module");

                    string handoff = Path.Combine(launch.Repo, ".armada", "handoff", "worker-" + h.Worker.Id + ".md");
                    AssertTrue(File.Exists(handoff), "the Worker's artifact is in the dock");
                    AssertContains(DiffBodyMarker, File.ReadAllText(handoff), "the artifact file carries the full diff");
                    AssertTrue(File.Exists(Path.Combine(launch.Repo, ".armada", "handoff", "worker-" + h.Worker.Id + ".diff")), "the diff file is in the dock");
                    AssertContains(Harness.ProjectContextMarker, File.ReadAllText(Path.Combine(launch.Repo, ".armada", "context", "project-context.md")), "the context file carries the context");

                    // R17-5.8: the artifacts are git-excluded, so status, add -A and the changed-file lists never see them.
                    string status = await SharedCloneGitFixture.RunGitAsync(launch.Repo, ct, "status", "--porcelain", "--untracked-files=all");
                    AssertFalse(status.Contains(".armada", StringComparison.Ordinal), "git status does not list .armada/: " + status);
                    string untracked = await SharedCloneGitFixture.RunGitAsync(launch.Repo, ct, "ls-files", "--others", "--exclude-standard");
                    AssertFalse(untracked.Contains(".armada", StringComparison.Ordinal), "untracked listing does not include .armada/");

                    // R17-5.6: the size is on the mission and in a mission.prompt_sized event with each section.
                    AssertEqual(launch.Text.Length, launch.Mission.PromptChars, "prompt characters recorded on the mission");
                    AssertTrue(launch.Mission.PromptTokens > 0, "prompt tokens recorded");
                    AssertTrue(launch.Events.Any(e => e.EventType == "mission.prompt_sized" && e.Payload != null && e.Payload.Contains("\"Sections\"", StringComparison.Ordinal)), "mission.prompt_sized with sections");
                }

                AssertTrue(referenced.Tokens * 2 <= BaselineTestEngineerTokens, "R17-5.9: at most half the R17-0.3 baseline on an API captain: " + referenced.Tokens);
                AssertTrue(cliReferenced.Tokens * 2 <= BaselineTestEngineerTokens, "R17-5.9: at most half the R17-0.3 baseline on Claude Code: " + cliReferenced.Tokens);
                AssertTrue(referenced.Tokens < packed.Tokens, "smaller than the packed prompt on the same build");
            }
        }

        private static async Task PackedAsync(CancellationToken ct)
        {
            using (Harness h = await Harness.CreateAsync(ct))
            {
                Captain blind = await h.ApiCaptainAsync(false, ct);
                Launch launch = await h.LaunchTestEngineerAsync(blind, true, ct);
                AssertContains(DiffBodyMarker, launch.Text, "the diff is pasted for a captain without file tools");
                AssertContains(Harness.ProjectContextMarker, launch.Text, "the project context is pasted");
                AssertFalse(Directory.Exists(Path.Combine(launch.Repo, ".armada", "context")), "no context files written");
                AssertTrue(launch.Mission.PromptChars > 0, "the packed prompt's size is recorded too");
            }
        }

        private static Task ScratchAsync(CancellationToken ct)
        {
            foreach (string path in new[] { ".armada/handoff/worker-msn_x.diff", ".armada/context/style-guide.md", ".armada/playbooks/01_x.md", ".armada\\context\\model-context.md" })
                AssertTrue(ScratchFileMatcher.IsScratchFile(path), path + " is scratch");
            AssertFalse(ScratchFileMatcher.IsScratchFile("docs/.armada.md"), "a file named like the directory is not scratch");
            AssertFalse(ScratchFileMatcher.IsScratchFile("tally/orders.py"), "work is not scratch");
            AssertEqual(".armada/context/project-context.md", DockArtifacts.ContextPathFor("Project Context"), "context path");
            return Task.CompletedTask;
        }

        private static string WorkerDiffSample()
        {
            return "diff --git a/tally/discounts.py b/tally/discounts.py\nnew file mode 100644\n--- /dev/null\n+++ b/tally/discounts.py\n@@ -0,0 +1,3 @@\n+class DiscountCode:\n+    " + DiffBodyMarker + "\n+        return 0\n"
                + "diff --git a/tally/orders.py b/tally/orders.py\n--- a/tally/orders.py\n+++ b/tally/orders.py\n@@ -1,2 +1,2 @@\n-old\n+new\n";
        }

        private sealed class Launch
        {
            public string Repo { get; set; } = "";
            public string Text { get; set; } = "";
            public long Tokens { get; set; } = 0;
            public Mission Mission { get; set; } = null!;
            public List<ArmadaEvent> Events { get; set; } = new List<ArmadaEvent>();
        }

        /// <summary>
        /// A Worker that implemented the discount-codes task on the tally seed (a real diff and a realistic output) and a
        /// Test Engineer stage behind it, launched into a fresh copy of the repository each time.
        /// </summary>
        private sealed class Harness : IDisposable
        {
            public const string ProjectContextMarker = "Tally is a small inventory and order-pricing library";

            public TestDatabase TestDb { get; private set; } = null!;
            public ArmadaSettings Settings { get; private set; } = null!;
            public MissionService Missions { get; private set; } = null!;
            public Vessel Vessel { get; private set; } = null!;
            public Mission Worker { get; private set; } = null!;
            public string Diff { get; private set; } = "";

            public static async Task<Harness> CreateAsync(CancellationToken ct)
            {
                Harness h = new Harness();
                h.TestDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = h.TestDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                h.Settings = new ArmadaSettings
                {
                    DocksDirectory = TestTemp.NewDirectory("stageref_docks"),
                    ReposDirectory = TestTemp.NewDirectory("stageref_repos"),
                    LogDirectory = TestTemp.NewDirectory("stageref_logs")
                };
                StubGitService git = new StubGitService();
                IDockService docks = new DockService(logging, db, h.Settings, git);
                ICaptainService captains = new CaptainService(logging, db, h.Settings, git, docks);
                h.Missions = new MissionService(logging, db, h.Settings, docks, captains, new PromptTemplateService(db, logging));

                Vessel vessel = new Vessel("tally", "https://example.invalid/tally.git");
                vessel.DefaultBranch = "main";
                vessel.ProjectContext = ProjectContextMarker + ". " + Repeat("Orders price lines in integer cents, tax is a whole percent rounded half up, and the store persists to one JSON file. ", 2400);
                vessel.StyleGuide = Repeat("Use plain unittest, integer cents everywhere, no floats for money, and type hints on public functions. ", 1600);
                vessel.EnableModelContext = true;
                vessel.ModelContext = Repeat("Run tests with python3 -m unittest discover -s tests -t . from the repository root. ", 1200);
                h.Vessel = await db.Vessels.CreateAsync(vessel);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("discounts") { Status = VoyageStatusEnum.InProgress });

                string probe = await SeedWithWorkAsync(ct);
                h.Diff = await SharedCloneGitFixture.RunGitAsync(probe, ct, "diff", "HEAD~1", "HEAD");
                AssertContains(DiffBodyMarker, h.Diff, "the Worker's diff carries the discount module");

                Mission worker = new Mission("Add discount codes [Worker]", "Add discount codes to tally.");
                worker.VesselId = h.Vessel.Id;
                worker.VoyageId = voyage.Id;
                worker.EmployeeName = LegacyPersonaDuties.Worker;
                worker.Status = MissionStatusEnum.Complete;
                worker.BranchName = "armada/discounts";
                worker.DiffSnapshot = h.Diff;
                worker.AgentOutput = WorkerOutput();
                h.Worker = await db.Missions.CreateAsync(worker);
                return h;
            }

            public async Task<Captain> ApiCaptainAsync(bool tools, CancellationToken ct)
            {
                ModelEndpoint endpoint = new ModelEndpoint { Name = "deepseek-like-" + Guid.NewGuid().ToString("N").Substring(0, 6), Model = "deepseek-chat" };
                endpoint.InferenceOptions = new InferenceOptions { ContextLength = 131072, ToolsEnabled = tools, McpToolsEnabled = false };
                endpoint = await TestDb.Driver.ModelEndpoints.CreateAsync(endpoint);
                Captain captain = new Captain("api-" + Guid.NewGuid().ToString("N").Substring(0, 6), AgentRuntimeEnum.ApiEndpoint);
                captain.ModelEndpointId = endpoint.Id;
                return await CaptainAssignmentFixture.CreateAsync(TestDb.Driver, captain);
            }

            public async Task<Captain> CliCaptainAsync(CancellationToken ct)
            {
                return await CaptainAssignmentFixture.CreateAsync(TestDb.Driver, new Captain("cc-" + Guid.NewGuid().ToString("N").Substring(0, 6), AgentRuntimeEnum.ClaudeCode));
            }

            public async Task<Launch> LaunchTestEngineerAsync(Captain captain, bool byReference, CancellationToken ct)
            {
                Settings.StageInstructionsByReference = byReference;
                Mission te = new Mission("Add discount codes [Test Engineer]", "Write tests for the discount-codes change.\n\n## Prior stage output\n\n" + PipelineHandoffContext.ArtifactPlaceholder + "\n");
                te.VesselId = Vessel.Id;
                te.VoyageId = Worker.VoyageId;
                te.EmployeeName = LegacyPersonaDuties.TestEngineer;
                te.DependsOnMissionId = Worker.Id;
                te.BranchName = Worker.BranchName;
                te.CaptainId = captain.Id;
                te = await TestDb.Driver.Missions.CreateAsync(te);

                string repo = await SeedWithWorkAsync(ct);
                await Missions.GenerateClaudeMdAsync(repo, te, Vessel, captain);
                string name = MissionPromptBuilder.GetInstructionsFileName(captain.Runtime.ToString());
                Launch launch = new Launch { Repo = repo, Text = File.ReadAllText(Path.Combine(repo, name)) };
                launch.Mission = (await TestDb.Driver.Missions.ReadAsync(te.Id))!;
                launch.Tokens = launch.Mission.PromptTokens ?? 0;
                launch.Events = await TestDb.Driver.Events.EnumerateByMissionAsync(te.Id);
                return launch;
            }

            public void Dispose()
            {
                TestDb?.Dispose();
            }

            private static async Task<string> SeedWithWorkAsync(CancellationToken ct)
            {
                string source = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "benchmarks", "e2e", "seeds", "existing");
                string repo = TestTemp.NewDirectory("stageref_tally");
                foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    string relative = Path.GetRelativePath(source, file);
                    if (relative.Contains("__pycache__", StringComparison.Ordinal)) continue;
                    string target = Path.Combine(repo, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target);
                }

                await SharedCloneGitFixture.RunGitAsync(repo, ct, "init", "-q", "-b", "main");
                await CommitAsync(repo, "seed", ct);
                File.WriteAllText(Path.Combine(repo, "tally", "discounts.py"), DiscountsModule());
                File.AppendAllText(Path.Combine(repo, "tally", "orders.py"), OrdersChange());
                File.AppendAllText(Path.Combine(repo, "tally", "cli.py"), CliChange());
                File.WriteAllText(Path.Combine(repo, "tests", "test_discounts.py"), DiscountTests());
                await CommitAsync(repo, "Add discount codes", ct);
                return repo;
            }

            private static async Task CommitAsync(string repo, string message, CancellationToken ct)
            {
                await SharedCloneGitFixture.RunGitAsync(repo, ct, "add", "-A");
                await SharedCloneGitFixture.RunGitAsync(repo, ct, "-c", "user.name=Armada Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", message);
            }

            private static string Repeat(string sentence, int length)
            {
                StringBuilder text = new StringBuilder();
                while (text.Length < length) text.Append(sentence);
                return text.ToString();
            }

            private static string DiscountsModule()
            {
                StringBuilder text = new StringBuilder("\"\"\"Discount codes for orders.\"\"\"\n\nfrom tally.money import percent_of\n\n\nclass DiscountCode:\n");
                text.Append("    def __init__(self, code, percent=None, amount_cents=None, min_subtotal_cents=0):\n");
                text.Append("        if (percent is None) == (amount_cents is None):\n            raise ValueError(\"give exactly one of percent or amount_cents\")\n");
                text.Append("        if percent is not None and not (0 < percent <= 100):\n            raise ValueError(\"percent must be in (0, 100]\")\n");
                text.Append("        if amount_cents is not None and amount_cents <= 0:\n            raise ValueError(\"amount_cents must be positive\")\n");
                text.Append("        self.code = code.strip().upper()\n        self.percent = percent\n        self.amount_cents = amount_cents\n        self.min_subtotal_cents = min_subtotal_cents\n\n");
                text.Append("    " + DiffBodyMarker + "\n        if subtotal_cents < self.min_subtotal_cents:\n            return 0\n");
                text.Append("        if self.percent is not None:\n            return percent_of(subtotal_cents, self.percent)\n        return min(self.amount_cents, subtotal_cents)\n\n");
                text.Append("    def to_dict(self):\n        data = {\"code\": self.code, \"min_subtotal_cents\": self.min_subtotal_cents}\n");
                text.Append("        if self.percent is not None:\n            data[\"percent\"] = self.percent\n        else:\n            data[\"amount_cents\"] = self.amount_cents\n        return data\n\n");
                text.Append("    @classmethod\n    def from_dict(cls, data):\n        return cls(data[\"code\"], data.get(\"percent\"), data.get(\"amount_cents\"), data.get(\"min_subtotal_cents\", 0))\n\n\n");
                text.Append("def find_code(discounts, code):\n    wanted = code.strip().upper()\n    for discount in discounts or []:\n        if discount.code == wanted:\n            return discount\n    raise ValueError(\"unknown discount code: \" + code)\n");
                return text.ToString();
            }

            private static string OrdersChange()
            {
                StringBuilder text = new StringBuilder("\n\n# Discounts\n");
                for (int i = 0; i < 30; i++)
                    text.Append("def discounted_total_").Append(i).Append("(order, discount):\n    subtotal = order.subtotal_cents()\n    return subtotal - discount.discount_for(subtotal)\n\n");
                return text.ToString();
            }

            private static string CliChange()
            {
                return "\n\ndef add_code_argument(parser):\n    parser.add_argument(\"--code\", default=None, help=\"discount code\")\n\n\ndef print_discount(order, out):\n    if order.discount_code:\n        out.write(\"discount %d.%02d\\n\" % divmod(order.discount_cents, 100))\n";
            }

            private static string DiscountTests()
            {
                StringBuilder text = new StringBuilder("import unittest\n\nfrom tally.discounts import DiscountCode\n\n\nclass DiscountCodeTests(unittest.TestCase):\n");
                for (int i = 1; i <= 25; i++)
                    text.Append("    def test_percent_").Append(i).Append("(self):\n        self.assertEqual(").Append(i).Append(", DiscountCode(\"x\", percent=").Append(i).Append(").discount_for(100))\n\n");
                text.Append("\nif __name__ == \"__main__\":\n    unittest.main()\n");
                return text.ToString();
            }

            private static string WorkerOutput()
            {
                StringBuilder text = new StringBuilder("I added tally/discounts.py with DiscountCode, wired discount codes into OrderService.place_order, the store and the CLI.\n\n");
                for (int i = 0; i < 120; i++)
                    text.Append("test_case_").Append(i).Append(" (tests.test_orders.OrderServiceTests.test_case_").Append(i).Append(") ... ok\n");
                text.Append("\n----------------------------------------------------------------------\nRan 120 tests in 0.412s\n\nOK\n");
                text.Append(Repeat("Notes: tax is charged on the subtotal minus the discount; an unknown code reserves no stock and raises ValueError. ", 6000));
                text.Append("\n[ARMADA:RESULT] COMPLETE\n");
                return text.ToString();
            }
        }
    }
}