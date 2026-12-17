namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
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
    /// Size the plan (R17-5.1 to R17-5.5): the size probe classes the e2e seeds' tasks from their repositories alone, the
    /// slice cap resolves from the pipeline or the probe, an over-cap plan goes back once and a second is accepted with a
    /// warning event, and an unlimited cap fans out exactly as 1.6.0 did.
    /// </summary>
    public sealed class SizeProbeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SizeProbe";

        private const string ThreeSlicePlan = "```armada-plan\n{\"missions\":[{\"title\":\"Alpha\",\"description\":\"do alpha\"},{\"title\":\"Bravo\",\"description\":\"do bravo\"},{\"title\":\"Charlie\",\"description\":\"do charlie\"}]}\n```\n";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "references_from_request", "Paths, dotted modules and symbols are read from the discount-codes request", ReferencesAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "seed_existing_discounts_is_medium", "On the tally seed the discount-codes task names orders.py, money.py and a new discounts.py: Medium, cap 2", ExistingDiscountsAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "seed_existing_small_tasks", "On the tally seed the cancel bug and low-stock tasks name nothing that resolves: Small, cap 1", ExistingSmallAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "seed_fresh_tasks_are_small", "On the empty seed the textkit and ttlcache tasks name one or two new files: Small, cap 1", FreshSmallAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "classifier_rules", "Files and lines decide; history decides only when nothing resolves", ClassifierAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "cap_resolution", "No pipeline cap uses the probe, 0 is unlimited, a number is the pipeline's", CapResolutionAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "probe_under_two_seconds_on_10000_files", "The probe measures a 10,000-file repository in under 2 seconds", TenThousandFilesAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "sizing_block_text", "The Architect's Sizing block carries the numbers, the evidence and the cap", SizingBlockAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "over_cap_bounces_once_then_accepts", "A plan over its cap goes back once through output repair; the second over-cap plan fans out with voyage.plan_over_cap", OverCapAsync, tags: new List<string> { TestTags.Reliability }),
                new TestCaseDescriptor(SuiteId, "within_cap_fans_out", "A plan within its cap fans out at once with no event", WithinCapAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "unlimited_is_1_6_0", "An unlimited cap (and no probe at all) fans out every slice at once, as 1.6.0 did", UnlimitedAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "probe_runs_once_per_architect", "EnsureProbeAsync measures once and reuses the stored probe; a failed probe leaves the plan uncapped", ProbeOnceAsync, tags: new List<string> { TestTags.Reliability })
            };
            return new TestSuiteDescriptor(SuiteId, "Size the plan (R17-5.1 to R17-5.5)", cases);
        }

        private static Task ReferencesAsync(CancellationToken ct)
        {
            SizeProbeReferenceSet set = SizeProbeReferences.Extract(TaskPrompt("existing-discounts"));
            AssertTrue(set.Paths.Contains("tally/discounts.py"), "new module path: " + String.Join(", ", set.Paths));
            AssertTrue(set.Modules.Contains("tally.money.percent_of"), "dotted module: " + String.Join(", ", set.Modules));
            foreach (string symbol in new[] { "OrderService", "DiscountCode", "place_order", "percent_of", "discount_for" })
                AssertTrue(set.Symbols.Contains(symbol), symbol + " read as a symbol: " + String.Join(", ", set.Symbols));
            AssertFalse(set.Symbols.Contains("Store"), "a capitalized word is not a symbol");
            AssertFalse(set.Symbols.Contains("Keep"), "a sentence start is not a symbol");

            SizeProbeReferenceSet urls = SizeProbeReferences.Extract("See https://example.invalid/docs/guide.md and ./src/app/main.ts, then tests/.");
            AssertFalse(urls.Paths.Any(p => p.Contains("example.invalid", StringComparison.Ordinal)), "URLs are not paths: " + String.Join(", ", urls.Paths));
            AssertTrue(urls.Paths.Contains("src/app/main.ts"), "leading ./ dropped: " + String.Join(", ", urls.Paths));
            AssertTrue(urls.Paths.Contains("tests/"), "directory reference kept: " + String.Join(", ", urls.Paths));
            AssertEqual(0, SizeProbeReferences.Extract(null).Paths.Count, "null request");
            return Task.CompletedTask;
        }

        private static async Task ExistingDiscountsAsync(CancellationToken ct)
        {
            string repo = await SeedRepoAsync("existing", ct);
            SizeProbeResult probe = await MeasureAsync(repo, TaskPrompt("existing-discounts"), ct);
            AssertTrue(probe.RepositoryFiles >= 14, "tracked files counted: " + probe.RepositoryFiles);
            AssertTrue(probe.Evidence.Any(e => e.StartsWith("tally/orders.py (", StringComparison.Ordinal)), "OrderService resolves to orders.py: " + String.Join("; ", probe.Evidence));
            AssertTrue(probe.Evidence.Any(e => e.StartsWith("tally/money.py (", StringComparison.Ordinal)), "tally.money resolves to money.py: " + String.Join("; ", probe.Evidence));
            AssertTrue(probe.Evidence.Contains("tally/discounts.py (new)"), "discounts.py is new: " + String.Join("; ", probe.Evidence));
            AssertEqual(1, probe.NewFiles, "one new file");
            AssertTrue(probe.CoveredLines > 100 && probe.CoveredLines < 400, "lines of the named modules: " + probe.CoveredLines);
            SizeClassEnum sizeClass = SizeProbeClassifier.Classify(probe.NamedFiles, probe.NewFiles, probe.CoveredLines, null, 0);
            AssertEqual(SizeClassEnum.Medium, sizeClass, "the discount task is Medium (" + probe.NamedFiles + " named, " + probe.CoveredLines + " lines)");
            AssertEqual(2, SizeProbeClassifier.RecommendedCap(sizeClass, new ArmadaSettings()), "cap 2");
        }

        private static async Task ExistingSmallAsync(CancellationToken ct)
        {
            string repo = await SeedRepoAsync("existing", ct);
            foreach (string task in new[] { "existing-cancel-bug", "existing-low-stock" })
            {
                SizeProbeResult probe = await MeasureAsync(repo, TaskPrompt(task), ct);
                SizeClassEnum sizeClass = SizeProbeClassifier.Classify(probe.NamedFiles, probe.NewFiles, probe.CoveredLines, null, 0);
                AssertEqual(SizeClassEnum.Small, sizeClass, task + " (" + String.Join("; ", probe.Evidence) + ")");
            }
        }

        private static async Task FreshSmallAsync(CancellationToken ct)
        {
            string repo = await SeedRepoAsync("fresh", ct);
            foreach (string task in new[] { "fresh-textkit", "fresh-ttlcache" })
            {
                SizeProbeResult probe = await MeasureAsync(repo, TaskPrompt(task), ct);
                SizeClassEnum sizeClass = SizeProbeClassifier.Classify(probe.NamedFiles, probe.NewFiles, probe.CoveredLines, null, 0);
                AssertEqual(SizeClassEnum.Small, sizeClass, task + " (" + String.Join("; ", probe.Evidence) + ")");
                AssertTrue(probe.NewFiles >= 1, task + " names a new file");
                AssertEqual(1, SizeProbeClassifier.RecommendedCap(sizeClass, new ArmadaSettings()), task + " cap 1");
            }
        }

        private static Task ClassifierAsync(CancellationToken ct)
        {
            AssertEqual(SizeClassEnum.Small, SizeProbeClassifier.Classify(0, 0, 0, null, 0), "nothing named, no history");
            AssertEqual(SizeClassEnum.Small, SizeProbeClassifier.Classify(1, 1, 300, null, 0), "two files, 300 lines");
            AssertEqual(SizeClassEnum.Medium, SizeProbeClassifier.Classify(2, 1, 130, null, 0), "three files");
            AssertEqual(SizeClassEnum.Medium, SizeProbeClassifier.Classify(1, 0, 301, null, 0), "one long file");
            AssertEqual(SizeClassEnum.Large, SizeProbeClassifier.Classify(6, 2, 100, null, 0), "eight files");
            AssertEqual(SizeClassEnum.Large, SizeProbeClassifier.Classify(2, 0, 1500, null, 0), "1500 lines");
            AssertEqual(SizeClassEnum.Small, SizeProbeClassifier.Classify(0, 0, 0, 5000, 2), "too little history is ignored");
            AssertEqual(SizeClassEnum.Small, SizeProbeClassifier.Classify(0, 0, 0, 150, 3), "small history");
            AssertEqual(SizeClassEnum.Medium, SizeProbeClassifier.Classify(0, 0, 0, 600, 3), "medium history");
            AssertEqual(SizeClassEnum.Large, SizeProbeClassifier.Classify(0, 0, 0, 1001, 3), "large history");
            AssertEqual(SizeClassEnum.Small, SizeProbeClassifier.Classify(1, 0, 50, 5000, 10), "named files win over history");
            AssertEqual(7, SizeProbe.CountChangedLines("diff --git a/x b/x\n--- a/x\n+++ b/x\n@@ -1,3 +1,4 @@\n-a\n+b\n+c\n d\ndiff --git a/y b/y\n--- a/y\n+++ b/y\n@@ -1 +1,3 @@\n-e\n+f\n+g\n+h\n"), "changed lines exclude headers");
            ArmadaSettings custom = new ArmadaSettings { ArchitectSliceCapSmall = 2, ArchitectSliceCapMedium = 3, ArchitectSliceCapLarge = 6 };
            AssertEqual(6, SizeProbeClassifier.RecommendedCap(SizeClassEnum.Large, custom), "server setting per class");
            return Task.CompletedTask;
        }

        private static Task CapResolutionAsync(CancellationToken ct)
        {
            AssertEqual(2, SizeProbeClassifier.ResolveCap(null, 2, out SliceCapSourceEnum probeSource), "unset uses the recommendation");
            AssertEqual(SliceCapSourceEnum.Probe, probeSource, "probe source");
            AssertNull(SizeProbeClassifier.ResolveCap(0, 2, out SliceCapSourceEnum unlimitedSource), "0 is unlimited");
            AssertEqual(SliceCapSourceEnum.Unlimited, unlimitedSource, "unlimited source");
            AssertEqual(5, SizeProbeClassifier.ResolveCap(5, 1, out SliceCapSourceEnum pipelineSource), "the pipeline's number wins");
            AssertEqual(SliceCapSourceEnum.Pipeline, pipelineSource, "pipeline source");
            return Task.CompletedTask;
        }

        private static async Task TenThousandFilesAsync(CancellationToken ct)
        {
            string repo = TestTemp.NewDirectory("sizeprobe_10k");
            for (int d = 0; d < 100; d++)
            {
                string dir = Path.Combine(repo, "src", "module" + d.ToString("D3"));
                Directory.CreateDirectory(dir);
                for (int f = 0; f < 100; f++)
                {
                    string name = "File" + f.ToString("D3") + ".cs";
                    string body = d == 42 && f == 7 ? "public class LedgerService\n{\n    public void PostEntry() { }\n}\n" : "// file " + d + "/" + f + "\nnamespace M" + d + " { }\n";
                    await File.WriteAllTextAsync(Path.Combine(dir, name), body, ct);
                }
            }
            await CommitAllAsync(repo, ct);

            SizeProbeResult probe = await MeasureAsync(repo, "Fix `LedgerService.PostEntry` in src/module001/File002.cs and update src/module003/ so the totals add up; add src/module999/New.cs.", ct);
            AssertEqual(10000, probe.RepositoryFiles, "every tracked file counted");
            AssertTrue(probe.Evidence.Any(e => e.StartsWith("src/module042/File007.cs", StringComparison.Ordinal)), "symbol definition found: " + String.Join("; ", probe.Evidence));
            AssertTrue(probe.Evidence.Any(e => e.StartsWith("src/module001/File002.cs", StringComparison.Ordinal)), "path found");
            AssertTrue(probe.NamedFiles >= 2 + SizeProbe.MaxFilesPerDirectory, "directory expanded to its cap: " + probe.NamedFiles);
            AssertEqual(1, probe.NewFiles, "new path");
            AssertTrue(probe.ProbeMs < 2000, "probe took " + probe.ProbeMs + " ms on 10,000 files");
        }

        private static Task SizingBlockAsync(CancellationToken ct)
        {
            SizeProbeResult probe = new SizeProbeResult
            {
                SizeClass = SizeClassEnum.Medium, RecommendedCap = 2, SliceCap = 2, CapSource = SliceCapSourceEnum.Probe,
                NamedFiles = 2, NewFiles = 1, CoveredLines = 130, RepositoryFiles = 14, RecentDiffLines = 120, RecentDiffSamples = 4,
                Evidence = new List<string> { "tally/orders.py (103 lines)", "tally/discounts.py (new)" }
            };
            string block = ArchitectPlanText.SizingBlock(probe);
            AssertContains("## Sizing", block);
            AssertContains("size Medium", block);
            AssertContains("2 existing files (130 lines) and 1 new path", block);
            AssertContains("the repository tracks 14 files", block);
            AssertContains("median of 120 lines (4 missions)", block);
            AssertContains("tally/orders.py (103 lines), tally/discounts.py (new)", block);
            AssertContains("plan at most 2 slices (for a Medium request)", block);
            AssertContains("integration slice counts toward the cap", block);
            AssertFalse(block.Contains('\u2014'), "no em-dash");

            probe.SliceCap = null;
            probe.CapSource = SliceCapSourceEnum.Unlimited;
            AssertContains("Slice cap: none", ArchitectPlanText.SizingBlock(probe));
            probe.SliceCap = 1;
            probe.CapSource = SliceCapSourceEnum.Pipeline;
            AssertContains("plan at most 1 slice (set by the pipeline)", ArchitectPlanText.SizingBlock(probe));
            AssertEqual("", ArchitectPlanText.SizingBlock(null), "no probe, no block");
            return Task.CompletedTask;
        }

        private static async Task OverCapAsync(CancellationToken ct)
        {
            using FanOutHarness h = await FanOutHarness.CreateAsync("overcap", ct);
            await h.WriteProbeAsync(1, SliceCapSourceEnum.Probe, ct);

            await h.Missions.HandleCompletionAsync(h.Captain, h.Architect.Id);
            Mission bounced = (await h.Db.Missions.ReadAsync(h.Architect.Id, ct))!;
            AssertEqual(MissionStatusEnum.Pending, bounced.Status, "the over-cap plan goes back to the Architect");
            AssertEqual(1, bounced.OutputRepairAttempts, "through output repair");
            string? note = MissionNotes.Get(bounced, MissionNoteKindEnum.OutputRepair);
            AssertNotNull(note, "repair note");
            AssertContains("3 slices but its slice cap is 1", note!);
            AssertEqual(1, (await h.WorkersAsync(ct)).Count, "nothing fanned out");
            AssertEqual(1, (await h.Db.Missions.ReadSizeProbeAsync(h.Architect.Id, ct))!.CapBounces, "bounce recorded");
            AssertEqual(0, (await h.Db.Events.EnumerateByTypeAsync(ArchitectSizingService.PlanOverCapEvent, 10, ct)).Count, "no warning yet");

            await h.RelaunchArchitectAsync(ct);
            await h.Missions.HandleCompletionAsync(h.Captain, h.Architect.Id);
            AssertEqual(3, (await h.WorkersAsync(ct)).Count, "the second over-cap plan is accepted");
            List<ArmadaEvent> warnings = await h.Db.Events.EnumerateByTypeAsync(ArchitectSizingService.PlanOverCapEvent, 10, ct);
            AssertEqual(1, warnings.Count, "one warning event");
            AssertEqual(h.Voyage.Id, warnings[0].VoyageId, "on the voyage");
            PlanOverCapEventPayload payload = JsonSerializer.Deserialize<PlanOverCapEventPayload>(warnings[0].Payload!)!;
            AssertEqual(3, payload.SliceCount, "slices");
            AssertEqual(1, payload.SliceCap, "cap");
            AssertEqual(1, payload.Bounces, "after one bounce");
            AssertEqual(SizeClassEnum.Small, payload.SizeClass, "size class");
        }

        private static async Task WithinCapAsync(CancellationToken ct)
        {
            using FanOutHarness h = await FanOutHarness.CreateAsync("withincap", ct);
            await h.WriteProbeAsync(4, SliceCapSourceEnum.Probe, ct);
            await h.Missions.HandleCompletionAsync(h.Captain, h.Architect.Id);
            AssertEqual(3, (await h.WorkersAsync(ct)).Count, "three slices within a cap of 4");
            AssertEqual(0, (await h.Db.Missions.ReadAsync(h.Architect.Id, ct))!.OutputRepairAttempts, "no repair");
            AssertEqual(0, (await h.Db.Events.EnumerateByTypeAsync(ArchitectSizingService.PlanOverCapEvent, 10, ct)).Count, "no warning");
        }

        private static async Task UnlimitedAsync(CancellationToken ct)
        {
            using (FanOutHarness h = await FanOutHarness.CreateAsync("unlimited", ct))
            {
                await h.WriteProbeAsync(null, SliceCapSourceEnum.Unlimited, ct);
                await h.Missions.HandleCompletionAsync(h.Captain, h.Architect.Id);
                AssertEqual(3, (await h.WorkersAsync(ct)).Count, "unlimited fans out every slice");
                AssertEqual(0, (await h.Db.Missions.ReadAsync(h.Architect.Id, ct))!.OutputRepairAttempts, "no repair when unlimited");
            }

            using (FanOutHarness h = await FanOutHarness.CreateAsync("noprobe", ct))
            {
                await h.Missions.HandleCompletionAsync(h.Captain, h.Architect.Id);
                AssertEqual(3, (await h.WorkersAsync(ct)).Count, "no probe fans out every slice, as 1.6.0 did");
                AssertEqual(0, (await h.Db.Events.EnumerateByTypeAsync(ArchitectSizingService.PlanOverCapEvent, 10, ct)).Count, "no warning");
            }
        }

        private static async Task ProbeOnceAsync(CancellationToken ct)
        {
            using FanOutHarness h = await FanOutHarness.CreateAsync("probeonce", ct);
            string repo = await SeedRepoAsync("existing", ct);
            Voyage voyage = (await h.Db.Voyages.ReadAsync(h.Voyage.Id, ct))!;
            voyage.MaxArchitectSlices = 3;
            await h.Db.Voyages.UpdateAsync(voyage, ct);
            Mission architect = (await h.Db.Missions.ReadAsync(h.Architect.Id, ct))!;
            architect.Description = TaskPrompt("existing-discounts");

            SizeProbeResult? first = await h.Context.ArchitectSizingService.EnsureProbeAsync(architect, null, repo, ct);
            AssertNotNull(first, "probe ran");
            AssertEqual(SizeClassEnum.Medium, first!.SizeClass, "Medium");
            AssertEqual(2, first.RecommendedCap, "recommended 2");
            AssertEqual(3, first.SliceCap, "the voyage's pipeline cap wins");
            AssertEqual(SliceCapSourceEnum.Pipeline, first.CapSource, "pipeline source");

            SizeProbeResult? second = await h.Context.ArchitectSizingService.EnsureProbeAsync(architect, null, TestTemp.NewDirectory("not_a_repo"), ct);
            AssertEqual(first.CreatedUtc, second!.CreatedUtc, "the stored probe is reused");

            Mission other = await h.Db.Missions.CreateAsync(new Mission("[Architect] other", "Fix tally/orders.py") { EmployeeName = "Architect", VoyageId = h.Voyage.Id }, ct);
            AssertNull(await h.Context.ArchitectSizingService.EnsureProbeAsync(other, null, TestTemp.NewDirectory("not_a_repo"), ct), "a probe that cannot run leaves the plan uncapped");
            AssertNull(await h.Db.Missions.ReadSizeProbeAsync(other.Id, ct), "nothing stored");
            Mission worker = await h.Db.Missions.CreateAsync(new Mission("[Worker] w") { EmployeeName = "Worker" }, ct);
            AssertNull(await h.Context.ArchitectSizingService.EnsureProbeAsync(worker, null, repo, ct), "only Architects are probed");
        }

        private static async Task<SizeProbeResult> MeasureAsync(string repo, string request, CancellationToken ct)
        {
            return await new SizeProbe(new LocalHostCommandExecutor()).MeasureAsync(repo, request, ct);
        }

        private static string TaskPrompt(string task)
        {
            string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "benchmarks", "e2e", "tasks", task, "task.json");
            E2eTask parsed = JsonSerializer.Deserialize<E2eTask>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            AssertTrue(parsed.Prompt.Length > 0, task + " has a prompt");
            return parsed.Prompt;
        }

        private static async Task<string> SeedRepoAsync(string seed, CancellationToken ct)
        {
            string source = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "benchmarks", "e2e", "seeds", seed);
            string repo = TestTemp.NewDirectory("sizeprobe_" + seed);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(source, file);
                if (relative.Contains("__pycache__", StringComparison.Ordinal)) continue;
                string target = Path.Combine(repo, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
            await CommitAllAsync(repo, ct);
            return repo;
        }

        private static async Task CommitAllAsync(string repo, CancellationToken ct)
        {
            await SharedCloneGitFixture.RunGitAsync(repo, ct, "init", "-q", "-b", "main");
            await SharedCloneGitFixture.RunGitAsync(repo, ct, "add", "-A");
            await SharedCloneGitFixture.RunGitAsync(repo, ct, "-c", "user.name=Armada Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "seed");
        }

        private sealed class E2eTask
        {
            public string Prompt { get; set; } = "";
        }

        private sealed class FanOutHarness : IDisposable
        {
            public TestDatabase TestDb { get; private set; } = null!;
            public DatabaseDriver Db => TestDb.Driver;
            public MissionService Missions { get; private set; } = null!;
            public MissionServiceContext Context { get; private set; } = null!;
            public Captain Captain { get; private set; } = null!;
            public Voyage Voyage { get; private set; } = null!;
            public Mission Architect { get; private set; } = null!;
            public Dock Dock { get; private set; } = null!;

            public static async Task<FanOutHarness> CreateAsync(string label, CancellationToken ct)
            {
                FanOutHarness h = new FanOutHarness();
                h.TestDb = await TestDatabaseHelper.CreateDatabaseAsync();
                DatabaseDriver db = h.TestDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings
                {
                    DocksDirectory = TestTemp.NewDirectory(label + "_docks"),
                    ReposDirectory = TestTemp.NewDirectory(label + "_repos"),
                    LogDirectory = TestTemp.NewDirectory(label + "_logs")
                };
                StubGitService git = new StubGitService { HeadCommitResult = "8888888888888888888888888888888888888888" };
                IDockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                h.Missions = new MissionService(logging, db, settings, docks, captains, git: git);
                h.Missions.OnGetMissionOutput = _ => ThreeSlicePlan;
                h.Context = h.Missions.Context;

                Vessel vessel = await db.Vessels.CreateAsync(new Vessel(label, "https://github.com/test/repo.git") { DefaultBranch = "main" }, ct);
                h.Captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain(label) { State = CaptainStateEnum.Working });
                h.Voyage = await db.Voyages.CreateAsync(new Voyage(label) { Status = VoyageStatusEnum.InProgress }, ct);
                h.Architect = await db.Missions.CreateAsync(new Mission("[Architect] Plan", "Plan it")
                {
                    VesselId = vessel.Id, VoyageId = h.Voyage.Id, EmployeeName = "Architect", Status = MissionStatusEnum.InProgress,
                    CaptainId = h.Captain.Id, BranchName = "armada/" + label + "/architect"
                }, ct);
                Dock dock = new Dock(vessel.Id) { CaptainId = h.Captain.Id, BranchName = h.Architect.BranchName, Active = true };
                dock.WorktreePath = Path.Combine(settings.DocksDirectory, vessel.Name, h.Architect.Id);
                Directory.CreateDirectory(dock.WorktreePath);
                h.Dock = await db.Docks.CreateAsync(dock, ct);
                h.Architect.DockId = h.Dock.Id;
                await db.Missions.UpdateAsync(h.Architect, ct);
                h.Captain.Assignment = h.Architect;
                await CaptainAssignmentFixture.UpdateAsync(db, h.Captain);
                Mission worker = await db.Missions.CreateAsync(new Mission("[Worker] Build", "Build it") { VesselId = vessel.Id, VoyageId = h.Voyage.Id, EmployeeName = "Worker", DependsOnMissionId = h.Architect.Id }, ct);
                await db.Missions.CreateAsync(new Mission("[Judge] Review", "Review it") { VesselId = vessel.Id, VoyageId = h.Voyage.Id, EmployeeName = "Judge", DependsOnMissionId = worker.Id }, ct);
                return h;
            }

            public async Task WriteProbeAsync(int? cap, SliceCapSourceEnum source, CancellationToken ct)
            {
                await Db.Missions.WriteSizeProbeAsync(new SizeProbeResult
                {
                    MissionId = Architect.Id, SizeClass = SizeClassEnum.Small, RecommendedCap = 1, SliceCap = cap, CapSource = source
                }, ct);
            }

            public async Task RelaunchArchitectAsync(CancellationToken ct)
            {
                Mission architect = (await Db.Missions.ReadAsync(Architect.Id, ct))!;
                architect.Status = MissionStatusEnum.InProgress;
                architect.CaptainId = Captain.Id;
                Dock dock = new Dock(architect.VesselId!) { CaptainId = Captain.Id, BranchName = architect.BranchName, Active = true };
                dock.WorktreePath = Path.Combine(TestTemp.NewDirectory("relaunch_dock"), architect.Id);
                Directory.CreateDirectory(dock.WorktreePath);
                dock = await Db.Docks.CreateAsync(dock, ct);
                architect.DockId = dock.Id;
                await Db.Missions.UpdateAsync(architect, ct);
                Captain captain = (await Db.Captains.ReadAsync(Captain.Id, ct))!;
                captain.State = CaptainStateEnum.Working;
                captain.Assignment = architect;
                await CaptainAssignmentFixture.UpdateAsync(Db, captain);
                Captain = captain;
            }

            public async Task<List<Mission>> WorkersAsync(CancellationToken ct)
            {
                List<Mission> all = await Db.Missions.EnumerateByVoyageAsync(Voyage.Id, ct);
                return all.Where(m => m.EmployeeName == "Worker").ToList();
            }

            public void Dispose()
            {
                TestDb?.Dispose();
            }
        }
    }
}
