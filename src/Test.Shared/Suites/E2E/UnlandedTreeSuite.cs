namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Client;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Voyages with landing mode None, with scripted captains and real git: a review dispatched with a parent key sends the work back,
    /// one merge lands the work with its correction, and a later voyage starts from work that has not landed.
    /// </summary>
    public sealed class UnlandedTreeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.UnlandedTree";
        private const string Defect = "The page has no edit button";
        private const int TimeoutMs = 60000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Work that waits for a merge", new List<TestCaseDescriptor>
            {
                ClientContract.Case(SuiteId, this, "a_review_by_parent_key_sends_work_back", "A Judge dispatched with parentKey starts a rework round, and merging the branch lands the correction too", ReworkAsync),
                ClientContract.Case(SuiteId, this, "a_voyage_starts_from_unlanded_work", "startFromMissionId starts a mission on finished work of another voyage, and a mission that cannot be started from is refused with what to do", StartAsync)
            });
        }

        private static async Task ReworkAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(fx.Server);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "tree").ConfigureAwait(false);
            int reviews = 0;
            organization.Play(captain.Name, run =>
            {
                string text = Instructions(run);
                string finding = Regex.Match(text, "fnd_[A-Za-z0-9_]+").Value;
                if (text.Contains("You are an Armada judge agent", StringComparison.Ordinal)) return Review(++reviews, finding);
                if (!text.Contains(ReworkPromptBuilder.SectionPrefix, StringComparison.Ordinal)) return new ScriptedCaptainScript().CommitFile("page.txt", "page\n").SubmitResult("Built the page.");
                return new ScriptedCaptainScript().CommitFile("edit.txt", "edit button\n")
                    .Call(StageSubmissionTools.SubmitResult, new { status = "complete", summary = "Added the button.", dispositions = new object[] { new { findingId = finding, disposition = "Fixed" } } });
            });

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "tree", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            List<Mission> missions = await RunAsync(c, fx, organization, setup, 4, new DispatchRequest { Title = "Page", Description = "Draw the page.", Key = "page", Duty = DutyEnum.Build },
                new DispatchRequest { Title = "Check the page", Description = "Judge the page.", ParentKey = "page", Duty = DutyEnum.Judge }).ConfigureAwait(false);
            string detail = Describe(missions, organization);
            AssertEqual(2, reviews, "the second review follows the rework: " + detail);
            AssertTrue(organization.Errors.IsEmpty, detail);
            Mission page = missions.Single(m => m.Title == "Page");
            Mission rework = missions.Single(m => m.ReworkRound > 0 && m.Duty == DutyEnum.Build);
            AssertEqual(page.BranchName, rework.BranchName, "the rework goes on with the work it corrects");

            // Nothing of the branch waits for anything any more, so merging the first mission lands its correction too.
            MergeEntry entry = (await c.MergeQueue.EnqueueAsync(Entry(setup, page)).ConfigureAwait(false))!;
            await c.MergeQueue.ProcessAsync(entry.Id).ConfigureAwait(false);
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                entry = (await c.MergeQueue.GetAsync(entry.Id).ConfigureAwait(false))!;
                return entry.Status == MergeStatusEnum.Landed || entry.Status == MergeStatusEnum.Failed;
            }, TimeoutMs).ConfigureAwait(false);
            AssertEqual(MergeStatusEnum.Landed, entry.Status, entry.TestOutput);
            string landed = await SharedCloneGitFixture.RunGitAsync(setup.BarePath, default, "ls-tree", "--name-only", "refs/heads/main").ConfigureAwait(false);
            AssertContains("page.txt", landed);
            AssertContains("edit.txt", landed);
            AssertEqual(MissionStatusEnum.Complete, (await c.Missions.GetAsync(page.Id).ConfigureAwait(false))!.Status, "what landed is complete");
        }

        private static async Task StartAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(fx.Server);
            await LiveServerSetup.CreateCaptainAsync(c, "start").ConfigureAwait(false);
            List<bool> sawFirst = new List<bool>();
            organization.Otherwise = run =>
            {
                sawFirst.Add(File.Exists(Path.Combine(run.WorkingDirectory, "file1.txt")));
                return new ScriptedCaptainScript().CommitFile("file" + sawFirst.Count + ".txt", "work\n").SubmitResult("Wrote a file.");
            };
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "start", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            Mission first = (await RunAsync(c, fx, organization, setup, 1, new DispatchRequest { Title = "First", Description = "Write a file.", Duty = DutyEnum.Build }).ConfigureAwait(false)).Single();
            // A settled voyage marks its earlier stages Complete; without a landing their work is still only on the branch.
            Mission stored = (await fx.Server.Database!.Missions.ReadAsync(first.Id).ConfigureAwait(false))!;
            stored.Status = MissionStatusEnum.Complete;
            await fx.Server.Database!.Missions.UpdateAsync(stored).ConfigureAwait(false);
            Mission second = (await RunAsync(c, fx, organization, setup, 1, new DispatchRequest { Title = "Second", Description = "Write another file.", Duty = DutyEnum.Build, StartFromMissionId = first.Id }).ConfigureAwait(false)).Single();
            AssertEqual("False,True", String.Join(",", sawFirst), Describe(new List<Mission> { first, second }, organization));
            AssertTrue(first.BranchName != second.BranchName, "on a branch of its own");

            foreach (string id in new[] { "msn_unknown", first.Id })
            {
                DispatchRequest request = new DispatchRequest { Title = "Third", Description = "Write a file.", StartFromMissionId = id };
                if (id == first.Id) { request.ParentKey = "second"; }
                string refusal = await RefusalAsync(() => c.Voyages.CreateAsync(Voyage(setup, new DispatchRequest { Title = "Second", Description = "x", Key = "second" }, request))).ConfigureAwait(false);
                AssertContains(id == first.Id ? "Leave startFromMissionId out" : "no such mission", refusal);
            }
        }

        private static async Task<string> RefusalAsync(Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                return ex.Message;
            }

            return "nothing was refused";
        }

        private static ScriptedCaptainScript Review(int round, string finding)
        {
            object[] findings = round != 1 ? Array.Empty<object>() : new object[] { new { file = "page.txt", line = 1, severity = "blocking", scenario = Defect, requiredFix = "Add it." } };
            object[] verifications = round == 1 ? Array.Empty<object>() : new object[] { new { findingId = finding, result = "Verified", evidence = "edit.txt adds the button." } };
            return new ScriptedCaptainScript().Call(StageSubmissionTools.SubmitVerdict, new
            {
                verdict = round == 1 ? "NEEDS_REVISION" : "PASS", correctness = "Read page.txt: " + (round == 1 ? "a to-do cannot be edited, which the request asks for." : "the button is there and saves the new text."),
                blastRadius = "The change touches the page only. No other file reads it, so nothing else behaves differently.",
                sourceFidelity = "The request asks for a page with an edit button. The diff holds that and nothing that was not asked for.",
                evidence = new { checksRun = new[] { "git show --stat" }, inspectedFiles = new[] { "page.txt" } }, findings, verifications
            });
        }

        private static string Instructions(ScriptedCaptainRun run)
        {
            string path = Path.Combine(run.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
            return run.Prompt + (File.Exists(path) ? "\n" + File.ReadAllText(path) : "");
        }

        private static MergeEntry Entry(VesselSetup setup, Mission mission)
        {
            return new MergeEntry(mission.BranchName!, "main") { VesselId = setup.Vessel.Id, MissionId = mission.Id };
        }

        private static VoyageCreateRequest Voyage(VesselSetup setup, params DispatchRequest[] missions)
        {
            foreach (DispatchRequest mission in missions) mission.VesselId = setup.Vessel.Id;
            return new VoyageCreateRequest { Title = "Tree", VesselId = setup.Vessel.Id, LandingMode = LandingModeEnum.None, Missions = missions.ToList() };
        }

        private static async Task<List<Mission>> RunAsync(ArmadaClient c, E2EServerFixture fx, ScriptedOrganization organization, VesselSetup setup, int expected, params DispatchRequest[] requests)
        {
            Voyage voyage = (await c.Voyages.CreateAsync(Voyage(setup, requests)).ConfigureAwait(false))!;
            AssertEqual(String.Join(",", requests.Select(r => r.Title + " " + r.Duty)), String.Join(",", (voyage.Assigned ?? new List<DispatchAssignment>()).Select(a => a.Title + " " + a.Duty)), "the answer says who does each mission");
            AssertTrue(voyage.Assigned!.All(a => !String.IsNullOrEmpty(a.Employee) && a.ChosenOver == null));
            List<Mission> missions = new List<Mission>();
            bool done = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                missions = await fx.Server.Database!.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
                // A stage that a later one depends on turns Complete when the voyage settles, which can be as soon as the last
                // stage finishes (issue 124); the others stay WorkProduced, their work not landed.
                HashSet<string> dependedOn = new HashSet<string>(missions.Where(m => !String.IsNullOrEmpty(m.DependsOnMissionId)).Select(m => m.DependsOnMissionId!), StringComparer.Ordinal);
                return missions.Count == expected && missions.All(m => m.Status == MissionStatusEnum.WorkProduced || (m.Status == MissionStatusEnum.Complete && dependedOn.Contains(m.Id)));
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(done, Describe(missions, organization) + String.Join("; ", (await c.Voyages.GetBlockersAsync(voyage.Id).ConfigureAwait(false))!.Blockers.Select(b => b.Reason + " " + b.Summary)));
            // The voyage gives up its slot on the vessel when the health loop settles it; the test server's loop is slow.
            done = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                await fx.Server.Admiral.HealthCheckAsync().ConfigureAwait(false);
                return (await c.Voyages.GetAsync(voyage.Id).ConfigureAwait(false))?.Status == VoyageStatusEnum.Complete;
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(done, "the voyage is complete, its work not landed");
            return missions;
        }

        private static string Describe(List<Mission> missions, ScriptedOrganization organization)
        {
            return String.Join("\n", missions.OrderBy(m => m.CreatedUtc).Select(m => m.Title + " " + m.Status + " " + m.FailureReason + " " + m.AssignmentBlocker?.Summary))
                + "\n" + String.Join("\n", organization.Runs.SelectMany(r => r.Calls.Select(call => r.LaunchNumber + " " + call.Tool + ": " + call.Text))) + "\n" + String.Join("; ", organization.Errors);
        }
    }
}
