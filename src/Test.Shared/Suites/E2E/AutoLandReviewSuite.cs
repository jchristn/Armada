namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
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
    /// Auto-land on a live Admiral with scripted captains (issue 124). A Reviewed pipeline whose Worker and Judge change no
    /// file ends, and its voyage settles, with landing mode None and LocalMerge: auto-land has nothing to decide, so it holds
    /// nothing. A change that auto-land does hold (over the file limit) waits in Review with an approval path, and approving it
    /// lands the work.
    /// </summary>
    public sealed class AutoLandReviewSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.AutoLandReview";
        private const int TimeoutMs = 60000;
        private const string TwoFiles = "Write two files.";
        private readonly ScriptedOrganization _Organization = new ScriptedOrganization();
        private E2EServerFixture? _Fixture = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AutoLandReviewSuite()
        {
            _Organization.Otherwise = Script;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(SuiteId, this, "no_change_pass_settles_with_mode_none", "With auto-land on and landing mode None, a Worker and a passing Judge that change nothing end and the voyage completes, with nothing left in Review",
                    (c, fx) => NoChangeAsync(c, LandingModeEnum.None), Prepare),
                ClientContract.Case(SuiteId, this, "no_change_pass_settles_with_local_merge", "With auto-land on and landing mode LocalMerge, a Worker and a passing Judge that change nothing end and the voyage completes, with nothing left in Review",
                    (c, fx) => NoChangeAsync(c, LandingModeEnum.LocalMerge), Prepare),
                ClientContract.Case(SuiteId, this, "held_change_is_approvable", "A change over the auto-land file limit waits in Review for a decision, review/approve accepts it and lands it, and the voyage completes",
                    HeldChangeAsync, Prepare)
            };
            return new TestSuiteDescriptor(SuiteId, "Auto-land and review end to end", cases);
        }

        #endregion

        #region Private-Methods

        private void Prepare(E2EServerFixture fx)
        {
            _Fixture = fx;
            _Organization.Install(fx.Server);
        }

        // The Worker reports a substantive result; with the marker it commits two files. The Judge passes the work through
        // the submit tool. Neither changes a file unless asked.
        private static ScriptedCaptainScript Script(ScriptedCaptainRun run)
        {
            string text = run.Prompt;
            string instructions = Path.Combine(run.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
            if (File.Exists(instructions)) text += "\n" + File.ReadAllText(instructions);
            if (text.Contains("You are an Armada judge agent", StringComparison.Ordinal))
            {
                return new ScriptedCaptainScript().Call("armada_submit_verdict", new
                {
                    verdict = "PASS",
                    correctness = "Read the brief and the branch; the result does what was asked and nothing else.",
                    blastRadius = "Nothing outside the brief is touched; no caller or configuration changes.",
                    sourceFidelity = "The result matches the repository as it stands; every claim was checked against the files.",
                    summary = "The work is correct and complete.",
                    evidence = new { checksRun = new[] { "git status (exit 0)" }, inspectedFiles = new[] { "README.md" } }
                });
            }

            ScriptedCaptainScript script = new ScriptedCaptainScript();
            if (text.Contains(TwoFiles, StringComparison.Ordinal))
                script.CommitFile("docs/one.md", "One\n").CommitFile("docs/two.md", "Two\n");
            StringBuilder summary = new StringBuilder("Audited docs/sample-workflow.md against the brief. ");
            for (int i = 0; i < 8; i++) summary.Append("Section ").Append(i + 1).Append(" reads correctly, its steps match the repository, and no change is needed. ");
            return script.SubmitResult(summary.ToString());
        }

        private async Task NoChangeAsync(ArmadaClient c, LandingModeEnum mode)
        {
            VesselSetup setup = await SetupAsync(c, mode, 0).ConfigureAwait(false);
            Voyage voyage = await DispatchAsync(c, setup, mode, "Audit the sample workflow document and report; change nothing.").ConfigureAwait(false);
            Voyage? now = await SettleAsync(c, voyage.Id).ConfigureAwait(false);
            List<Mission> missions = await MissionsAsync(voyage.Id).ConfigureAwait(false);
            string detail = Detail(missions);
            AssertFalse(missions.Any(m => m.Status == MissionStatusEnum.Review), "no mission is held in Review: " + detail);
            AssertEqual(VoyageStatusEnum.Complete, now?.Status, "the voyage settles: " + detail);
            Mission judge = missions.Single(m => m.Duty == DutyEnum.Judge);
            AssertTrue(judge.Status == MissionStatusEnum.Complete || judge.Status == MissionStatusEnum.WorkProduced, "the Judge ended: " + detail);
            AssertNoErrors();
        }

        private async Task HeldChangeAsync(ArmadaClient c, E2EServerFixture fx)
        {
            VesselSetup setup = await SetupAsync(c, LandingModeEnum.LocalMerge, 1).ConfigureAwait(false);
            Voyage voyage = await DispatchAsync(c, setup, LandingModeEnum.LocalMerge, TwoFiles).ConfigureAwait(false);
            Mission? held = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                held = (await MissionsAsync(voyage.Id).ConfigureAwait(false)).FirstOrDefault(m => m.Status == MissionStatusEnum.Review);
                return held != null;
            }, TimeoutMs).ConfigureAwait(false);
            AssertNotNull(held, "the change over the file limit is held: " + Detail(await MissionsAsync(voyage.Id).ConfigureAwait(false)));
            AssertContains("Auto-land held", held!.ReviewComment ?? "", "it says why");
            AssertTrue(held.RequiresReview, "a held mission waits for an explicit decision");

            Mission? approved = await c.Missions.ApproveReviewAsync(held.Id, new MissionReviewApproveRequest { Comment = "Land it" }).ConfigureAwait(false);
            AssertNotNull(approved, "review/approve answers");
            Voyage? now = await SettleAsync(c, voyage.Id).ConfigureAwait(false);
            List<Mission> missions = await MissionsAsync(voyage.Id).ConfigureAwait(false);
            AssertEqual(VoyageStatusEnum.Complete, now?.Status, "the voyage settles: " + Detail(missions));
            AssertEqual(MissionStatusEnum.Complete, missions.Single(m => m.Id == held.Id).Status, "the approved change landed: " + Detail(missions));
            AssertNoErrors();
        }

        private static async Task<VesselSetup> SetupAsync(ArmadaClient c, LandingModeEnum mode, int maxFiles)
        {
            await LiveServerSetup.CreateCaptainAsync(c, "autoland-a").ConfigureAwait(false);
            await LiveServerSetup.CreateCaptainAsync(c, "autoland-b").ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "autoland", mode).ConfigureAwait(false);
            setup.Vessel.AutoLandEnabled = true;
            setup.Vessel.AutoLandMaxFiles = maxFiles;
            setup.Vessel = (await c.Vessels.UpdateAsync(setup.Vessel.Id, setup.Vessel).ConfigureAwait(false))!;
            AssertTrue(setup.Vessel.AutoLandEnabled, "auto-land is on");
            return setup;
        }

        private static async Task<Voyage> DispatchAsync(ArmadaClient c, VesselSetup setup, LandingModeEnum mode, string description)
        {
            VoyageCreateRequest create = new VoyageCreateRequest { Title = "Auto-land " + mode, VesselId = setup.Vessel.Id, Pipeline = "Reviewed", LandingMode = mode };
            create.Missions.Add(new DispatchRequest { VesselId = setup.Vessel.Id, Title = "Sample workflow", Description = description });
            return (await c.Voyages.CreateAsync(create).ConfigureAwait(false))!;
        }

        private async Task<Voyage?> SettleAsync(ArmadaClient c, string voyageId)
        {
            Voyage? now = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                now = await c.Voyages.GetAsync(voyageId).ConfigureAwait(false);
                return now != null && (now.Status == VoyageStatusEnum.Complete || now.Status == VoyageStatusEnum.Failed || now.Status == VoyageStatusEnum.Cancelled
                    || (await MissionsAsync(voyageId).ConfigureAwait(false)).Any(m => m.Status == MissionStatusEnum.Review && m.Duty == DutyEnum.Judge));
            }, TimeoutMs).ConfigureAwait(false);
            // A held Judge never lets the voyage settle; give a late settlement a moment before reading it.
            await Task.Delay(2000).ConfigureAwait(false);
            return await c.Voyages.GetAsync(voyageId).ConfigureAwait(false);
        }

        private async Task<List<Mission>> MissionsAsync(string voyageId)
        {
            return (await _Fixture!.Server.Database!.Missions.EnumerateByVoyageAsync(voyageId).ConfigureAwait(false)).OrderBy(m => m.CreatedUtc).ToList();
        }

        private static string Detail(List<Mission> missions)
        {
            return String.Join("; ", missions.Select(m => (m.EmployeeName ?? m.Title) + " " + m.Status + " requiresReview=" + m.RequiresReview + " " + m.ReviewComment + " " + m.FailureReason));
        }

        private void AssertNoErrors()
        {
            AssertTrue(_Organization.Errors.IsEmpty, "scripted captains: " + String.Join("; ", _Organization.Errors));
            List<string> refused = _Organization.Runs.SelectMany(r => r.Calls.Where(call => call.IsError).Select(call => r.CaptainName + " " + call.Tool + ": " + call.Text)).ToList();
            AssertTrue(refused.Count == 0, "no call was refused: " + String.Join("; ", refused));
        }

        #endregion
    }
}
