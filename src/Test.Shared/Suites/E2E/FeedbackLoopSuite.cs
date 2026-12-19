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
    /// The feedback loop on one live Admiral with scripted captains (AG-7.31): a review raises three findings over MCP, the
    /// rework fixes one, defers one and rejects one, the rejected one becomes a dispute that the executive decides, the review passes,
    /// the change lands, and the closed lineage counts all of it.
    /// </summary>
    public sealed class FeedbackLoopSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.FeedbackLoop";
        private const int TimeoutMs = 180000;
        private const string EmptyInput = "An empty body is posted and accepted.";
        private const string NoLimit = "A body of ten megabytes is posted and accepted.";
        private const string WrongName = "The field is called name and the caller sends title.";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The feedback loop end to end", new List<TestCaseDescriptor>
            {
                ClientContract.Case(SuiteId, this, "fixed_deferred_disputed", "Findings are fixed, deferred and disputed, the executive decides the dispute, the change lands and the lineage's retrospective counts them", LoopAsync)
            });
        }

        private static async Task LoopAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(fx.Server);
            int reviews = 0;
            foreach (string label in new[] { "loop-a", "loop-b" })
            {
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, label).ConfigureAwait(false);
                organization.Play(captain.Name, run => Script(run, () => System.Threading.Interlocked.Increment(ref reviews)));
            }

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "loop", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            Pipeline pipeline = (await c.Pipelines.CreateAsync(new Pipeline
            {
                Name = "Loop" + ClientContract.Suffix(), JudgeStrength = JudgeStrengthPolicyEnum.Off,
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 }, new PipelineStage { EmployeeName = "Judge", Order = 2 } }
            }).ConfigureAwait(false))!;
            VoyageCreateRequest create = new VoyageCreateRequest { Title = "Loop", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            create.Missions.Add(new DispatchRequest { VesselId = setup.Vessel.Id, Title = "Check the body", Description = "Refuse an empty body." });
            Voyage voyage = (await c.Voyages.CreateAsync(create).ConfigureAwait(false))!;

            Voyage? now = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                now = await c.Voyages.GetAsync(voyage.Id).ConfigureAwait(false);
                return now != null && now.Status == VoyageStatusEnum.Complete;
            }, TimeoutMs).ConfigureAwait(false);
            string detail = await DescribeAsync(fx, voyage, organization).ConfigureAwait(false);
            AssertEqual(VoyageStatusEnum.Complete, now?.Status, detail);
            AssertTrue(organization.Errors.IsEmpty, detail);

            List<Finding> findings = (await c.Findings.EnumerateAsync(new FindingEnumerateRequest { VoyageId = voyage.Id }).ConfigureAwait(false))!.Objects;
            AssertEqual(3, findings.Count, detail);
            AssertTrue(findings.All(f => f.State == FindingStateEnum.Closed), detail);
            Finding fixedOne = findings.Single(f => f.Scenario == EmptyInput);
            AssertEqual(FindingDispositionEnum.Fixed, fixedOne.Disposition);
            AssertEqual(FindingVerificationEnum.Verified, fixedOne.Verification);
            AssertEqual(true, fixedOne.Upheld);
            Finding deferred = findings.Single(f => f.Scenario == NoLimit);
            AssertEqual(FindingDispositionEnum.Deferred, deferred.Disposition);
            AssertNotNull(deferred.DeferredObjectiveId, "on the backlog");
            Finding rejected = findings.Single(f => f.Scenario == WrongName);
            AssertEqual(false, rejected.Upheld, "overruled");

            Dispute dispute = (await c.Disputes.GetAsync(rejected.Id).ConfigureAwait(false))!;
            AssertEqual(DisputeStateEnum.Decided, dispute.State, detail);
            AssertEqual(DisputeDecisionEnum.Overrule, dispute.Decision);
            AssertNotNull(dispute.DecidedByEmployeeId, "the executive over both decided it, not a person");
            AssertNull(dispute.DecidedByUserId);
            AssertContains("title is an alias", dispute.Addressee.Text);
            AssertContains("no alias", dispute.Author.Text);

            Mission built = (await fx.Server.Database!.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false)).First(m => m.LineageId != null);
            await c.Lineages.CloseAsync(built.LineageId!).ConfigureAwait(false);
            LineageRetrospective retrospective = (await c.Lineages.GetRetrospectiveAsync(built.LineageId!).ConfigureAwait(false))!;
            AssertEqual(3L, retrospective.Findings.Total);
            AssertEqual(1L, retrospective.Findings.Fixed);
            AssertEqual(1L, retrospective.Findings.Deferred);
            AssertEqual(1L, retrospective.Findings.Rejected);
            AssertEqual(0L, retrospective.Findings.Open);
            AssertEqual(1L, retrospective.Disputes);
            AssertTrue((await AttributionCheck.AssertAsync(fx.Server.Database!).ConfigureAwait(false)).Contains("disputes"), "every row says whose work it is (AG-9.1)");
        }

        private static ScriptedCaptainScript Script(ScriptedCaptainRun run, Func<int> nextReview)
        {
            string text = run.Prompt;
            if (!run.IsMission)
                return new ScriptedCaptainScript().Call("decide_dispute", new { findingId = Regex.Match(text, "fnd_[A-Za-z0-9_]+").Value, decision = "Overrule", reason = "The alias is documented." }).Say("Decided.");
            string instructions = Path.Combine(run.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
            if (File.Exists(instructions)) text += "\n" + File.ReadAllText(instructions);
            string empty = IdOf(text, EmptyInput);
            string limit = IdOf(text, NoLimit);
            string name = IdOf(text, WrongName);
            if (text.Contains("You are an Armada judge agent", StringComparison.Ordinal)) return Review(nextReview(), empty, name);
            ScriptedCaptainScript script = new ScriptedCaptainScript().CommitFile("body.txt", "Refuse an empty body " + run.LaunchNumber + "\n");
            if (empty.Length == 0) return script.SubmitResult("Built it.");
            return script.Call(StageSubmissionTools.SubmitResult, new
            {
                status = "complete", summary = "Answered the review.",
                dispositions = new object[]
                {
                    new { findingId = empty, disposition = "Fixed" },
                    new { findingId = limit, disposition = "Deferred", reason = "No limit was asked for." },
                    new { findingId = name, disposition = "Rejected", reason = "title is an alias of name." }
                }
            });
        }

        private static ScriptedCaptainScript Review(int round, string empty, string name)
        {
            object[] findings = round != 1 ? Array.Empty<object>() : new object[]
            {
                new { file = "body.txt", line = 1, severity = "blocking", scenario = EmptyInput, requiredFix = "Refuse it." },
                new { file = "body.txt", line = 1, severity = "non_blocking", scenario = NoLimit, requiredFix = "Set a limit." },
                new { file = "body.txt", line = 1, severity = "blocking", scenario = WrongName, requiredFix = "Read title." }
            };
            object[] verifications = round != 2 ? Array.Empty<object>() : new object[]
            {
                new { findingId = empty, result = "Verified", evidence = "An empty body is refused now." },
                new { findingId = name, result = "Reopened", evidence = "The reader has no alias." }
            };
            return new ScriptedCaptainScript().Call(StageSubmissionTools.SubmitVerdict, new
            {
                verdict = round < 3 ? "FAIL" : "PASS", correctness = "Read body.txt and sent an empty body: it is " + (round == 1 ? "accepted, which is wrong." : "refused with an error, and a body with a name still passes."),
                blastRadius = "The change touches one file, body.txt. No other file reads it, so callers that send a name see no difference.",
                sourceFidelity = "The request asks for one thing, that an empty body is refused. The diff adds that check and nothing that was not asked for.", evidence = new { checksRun = new[] { "git show --stat" }, inspectedFiles = new[] { "body.txt" } }, findings, verifications
            });
        }

        // A finding is listed as "- fnd_x (...)" with its scenario before the next one.
        private static string IdOf(string text, string scenario)
        {
            foreach (string part in Regex.Split(text, "(?=- fnd_[A-Za-z0-9_]+ \\()"))
                if (part.StartsWith("- fnd_", StringComparison.Ordinal) && part.Contains(scenario, StringComparison.Ordinal)) return Regex.Match(part, "fnd_[A-Za-z0-9_]+").Value;
            return "";
        }

        private static async Task<string> DescribeAsync(E2EServerFixture fx, Voyage voyage, ScriptedOrganization organization)
        {
            List<Mission> missions = await fx.Server.Database!.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
            return String.Join("\n", missions.OrderBy(m => m.CreatedUtc).Select(m => m.Title + " " + m.Status + " " + m.FailureReason + " " + m.AssignmentBlocker?.Summary))
                + "\n" + String.Join("\n", organization.Runs.SelectMany(r => r.Calls.Select(call => r.CaptainName + " " + r.LaunchNumber + " " + call.Tool + ": " + call.Text)))
                + "\n" + String.Join("; ", organization.Errors);
        }
    }
}
