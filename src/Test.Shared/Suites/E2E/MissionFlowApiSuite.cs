namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// GET /api/v1/missions/{id}/flow: the whole journey from any of its stages, runs with their own tokens, reworks,
    /// rescues, plans and linked missions, nothing invented for what was not recorded, and the read rules of a mission.
    /// </summary>
    public sealed class MissionFlowApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.MissionFlow";
        private const string Diff = "diff --git a/a.cs b/a.cs\n--- a/a.cs\n+++ b/a.cs\n@@ -1 +1,2 @@\n-old\n+new\n+more\ndiff --git a/b.cs b/b.cs\n--- a/b.cs\n+++ b/b.cs\n@@ -0,0 +1 @@\n+one\n";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("rework_journey", "A rework loop reads the same from every stage, with runs, tokens per run, findings, diff size and children", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-2);
                string build, review, rework, second, child;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Flow voyage" }).ConfigureAwait(false);
                    build = await StageAsync(db, user, voyage.Id, "Add the table [Worker]", DutyEnum.Build, null, t0, m => { m.Description = "Add a table."; m.Status = MissionStatusEnum.WorkProduced; m.StartedUtc = t0.AddMinutes(20); m.CompletedUtc = t0.AddMinutes(30); m.CommitHash = "abc1234"; m.DiffSnapshot = Diff; m.TierUpCount = 1; }).ConfigureAwait(false);
                    review = await StageAsync(db, user, voyage.Id, "Add the table [Judge]", DutyEnum.Judge, build, t0.AddSeconds(1), m => { m.Status = MissionStatusEnum.Failed; m.FailureReason = "Rejected"; }).ConfigureAwait(false);
                    rework = await StageAsync(db, user, voyage.Id, "Rework 1: Add the table [Worker]", DutyEnum.Build, review, t0.AddMinutes(40), m => { m.ReworkRound = 1; m.Status = MissionStatusEnum.WorkProduced; }).ConfigureAwait(false);
                    second = await StageAsync(db, user, voyage.Id, "[Judge] Review rework 1: Add the table", DutyEnum.Judge, rework, t0.AddMinutes(40).AddSeconds(1), m => m.Status = MissionStatusEnum.Pending).ConfigureAwait(false);
                    child = await StageAsync(db, user, voyage.Id, "Build on the table", DutyEnum.Build, null, t0.AddMinutes(41), m => m.ParentMissionId = build).ConfigureAwait(false);

                    await OutcomeAsync(db, user, build, 1, StageDispositionEnum.TieredUp, "model-a", t0, t0.AddMinutes(10)).ConfigureAwait(false);
                    await OutcomeAsync(db, user, build, 2, StageDispositionEnum.Completed, "model-b", t0.AddMinutes(20), t0.AddMinutes(30)).ConfigureAwait(false);
                    await UsageAsync(db, user, build, "model-a", 100, 10, t0.AddMinutes(10), 0.25).ConfigureAwait(false);
                    await UsageAsync(db, user, build, "model-b", 200, 20, t0.AddMinutes(30), 0.5).ConfigureAwait(false);
                    await db.StageSubmissions.CreateAsync(new StageSubmission
                    {
                        TenantId = user.TenantId, MissionId = review, AttemptId = "a1", EmployeeName = "Judge", Kind = StageSubmissionKindEnum.Verdict,
                        Submission = new StageSubmissionEnvelope
                        {
                            Kind = StageSubmissionKindEnum.Verdict,
                            Verdict = new StageVerdictSubmission { Verdict = "FAIL", Summary = "Two defects.", Findings = new List<StageFinding> { new StageFinding { Severity = "blocking", Scenario = "one" }, new StageFinding { Severity = "blocking", Scenario = "two" } } }
                        }
                    }).ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                MissionFlow flow = await GetAsync(client, review).ConfigureAwait(false);
                AssertEqual(review, flow.MissionId, "the stage that was asked for");
                AssertEqual("Add the table", flow.Title, "title without the employee");
                AssertEqual("Flow voyage", flow.VoyageTitle, "voyage");
                AssertEqual("Add a table.", flow.Request.Brief, "brief of the first stage");
                AssertEqual(build + "," + review + "," + rework + "," + second, String.Join(",", flow.Stages.Select(s => s.MissionId)), "the whole journey in order");
                foreach (string id in new[] { build, rework, second })
                    AssertEqual(4, (await GetAsync(client, id).ConfigureAwait(false)).Stages.Count, "the same journey from " + id);

                MissionFlowStage first = flow.Stages[0];
                AssertEqual(2, first.RunCount, "a tier-up is a second run");
                AssertEqual(StageDispositionEnum.TieredUp, first.Runs[0].Disposition, "first run");
                AssertEqual("model-b", first.Runs[1].Model, "second run");
                AssertEqual(100L, first.Runs[0].Usage!.InputTokens, "tokens of the first run");
                AssertEqual(200L, first.Runs[1].Usage!.InputTokens, "tokens of the second run");
                AssertEqual(300L, first.Usage!.InputTokens, "tokens of the stage");
                AssertEqual(0.75m, first.Usage.Cost!.Amount, "reported cost shows without pricing");
                AssertEqual(2, first.Diff!.Files, "files");
                AssertEqual(3, first.Diff.Added, "added");
                AssertEqual(1, first.Diff.Removed, "removed");
                AssertEqual("FAIL", flow.Stages[1].Verdict, "verdict");
                AssertEqual(2, flow.Stages[1].FindingCount, "findings");
                AssertEqual("Two defects.", flow.Stages[1].SubmissionSummary, "summary");
                AssertEqual(1, flow.Stages[2].ReworkRound, "rework round");

                MissionFlowStage waiting = flow.Stages[3];
                AssertEqual(1, waiting.Runs.Count, "a stage that has not started has one run");
                AssertNull(waiting.Runs[0].StartedUtc, "without a start");
                AssertNull(waiting.Usage, "no tokens is null, not zero");
                AssertNull(waiting.Diff, "no diff is null");
                AssertNull(waiting.FindingCount, "no submission is null");
                MissionFlowLink link = flow.Links.Single();
                AssertEqual(child, link.MissionId, "child");
                AssertEqual(MissionFlowLinkKindEnum.Child, link.Kind, "kind");
                AssertEqual(build, link.StageMissionId, "tied to the stage it builds on");

                MissionFlow childFlow = await GetAsync(client, child).ConfigureAwait(false);
                AssertEqual(MissionFlowLinkKindEnum.Parent, childFlow.Links.Single().Kind, "the child links its parent");
            }));

            cases.Add(CaseAsync("plan_and_slices", "A slice's journey starts at its plan; the other slices are links", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-1);
                string plan, one, oneReview, two;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Slices" }).ConfigureAwait(false);
                    plan = await StageAsync(db, user, voyage.Id, "The goal [Architect]", DutyEnum.Plan, null, t0, null).ConfigureAwait(false);
                    one = await StageAsync(db, user, voyage.Id, "Slice one [Worker]", DutyEnum.Build, plan, t0.AddMinutes(1), null).ConfigureAwait(false);
                    oneReview = await StageAsync(db, user, voyage.Id, "Slice one [Judge]", DutyEnum.Judge, one, t0.AddMinutes(2), null).ConfigureAwait(false);
                    two = await StageAsync(db, user, voyage.Id, "Slice two [Worker]", DutyEnum.Build, plan, t0.AddMinutes(3), null).ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                MissionFlow slice = await GetAsync(client, oneReview).ConfigureAwait(false);
                AssertEqual(plan + "," + one + "," + oneReview, String.Join(",", slice.Stages.Select(s => s.MissionId)), "plan, build, review");
                AssertEqual("Slice one", slice.Title, "the slice's own title");
                AssertEqual(two, slice.Links.Single().MissionId, "the other slice");
                AssertEqual(MissionFlowLinkKindEnum.Slice, slice.Links.Single().Kind, "as a slice");
                MissionFlow planner = await GetAsync(client, plan).ConfigureAwait(false);
                AssertEqual(1, planner.Stages.Count, "the plan alone");
                AssertEqual(2, planner.LinkCount, "with both slices linked");
            }));

            cases.Add(CaseAsync("rescue_and_live_run", "A rescue belongs to the journey of what it rescues; a running relaunch is a run without an end; no employee stays null", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddMinutes(-50);
                string original, rescue;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    original = await StageAsync(db, user, null, "Fix the login", null, null, t0, m => { m.Status = MissionStatusEnum.Failed; m.FailureReason = "Tests failed"; m.StartedUtc = t0; m.CompletedUtc = t0.AddMinutes(5); }).ConfigureAwait(false);
                    rescue = await StageAsync(db, user, null, "[Rescue] Fix the login", DutyEnum.Build, null, t0.AddMinutes(10), m => { m.IsRescue = true; m.RescueOfMissionId = original; m.Status = MissionStatusEnum.InProgress; m.StartedUtc = t0.AddMinutes(20); }).ConfigureAwait(false);
                    await OutcomeAsync(db, user, rescue, 1, StageDispositionEnum.Interrupted, "model-a", t0.AddMinutes(11), t0.AddMinutes(15)).ConfigureAwait(false);
                    await db.Incidents.CreateAsync(new Incident { TenantId = user.TenantId, UserId = user.UserId, Title = "Failed", MissionId = original, RescueMissionIds = new List<string> { rescue } }).ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                foreach (string id in new[] { original, rescue })
                {
                    MissionFlow flow = await GetAsync(client, id).ConfigureAwait(false);
                    AssertEqual(original + "," + rescue, String.Join(",", flow.Stages.Select(s => s.MissionId)), "both, from " + id);
                    AssertEqual("Fix the login", flow.Title, "title of the original");
                    AssertNull(flow.Stages[0].EmployeeName, "no employee");
                    AssertNull(flow.Stages[0].Duty, "no duty");
                    AssertEqual(original, flow.Stages[1].RescueOfMissionId, "rescue of");
                    AssertEqual(2, flow.Stages[1].Runs.Count, "the interrupted run and the live one");
                    AssertNull(flow.Stages[1].Runs[1].EndedUtc, "the live run has no end");
                    AssertNotNull(flow.Stages[1].Runs[1].StartedUtc, "but a start");
                    AssertNull(flow.Stages[1].Runs[1].Disposition, "and no disposition");
                }
            }));

            cases.Add(CaseAsync("scoping", "The journey follows the read rules of the mission, and leaves out what the caller may not read", async (fx, user) =>
            {
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "flow-other", false, user.TenantId).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "flow-admin", true, user.TenantId).ConfigureAwait(false);
                E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "flow-stranger", true).ConfigureAwait(false);
                string mine, theirs;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Shared" }).ConfigureAwait(false);
                    mine = await StageAsync(db, user, voyage.Id, "Mine [Worker]", DutyEnum.Build, null, DateTime.UtcNow, null).ConfigureAwait(false);
                    theirs = await StageAsync(db, other, voyage.Id, "Mine [Judge]", DutyEnum.Judge, mine, DateTime.UtcNow, null).ConfigureAwait(false);
                }

                string path = "/api/v1/missions/" + mine + "/flow";
                using HttpClient owner = user.CreateClient(fx.BaseUrl);
                using HttpClient colleague = other.CreateClient(fx.BaseUrl);
                using HttpClient tenantAdmin = admin.CreateClient(fx.BaseUrl);
                using HttpClient outsider = stranger.CreateClient(fx.BaseUrl);
                AssertEqual(1, (await GetAsync(owner, mine).ConfigureAwait(false)).Stages.Count, "the owner does not see the other person's stage");
                AssertEqual(2, (await GetAsync(tenantAdmin, mine).ConfigureAwait(false)).Stages.Count, "a tenant admin sees both");
                AssertEqual(2, (await GetAsync(fx.AuthClient, mine).ConfigureAwait(false)).Stages.Count, "a global admin sees both");
                AssertStatusCode(HttpStatusCode.NotFound, await colleague.GetAsync(path).ConfigureAwait(false), "another user of the tenant");
                AssertStatusCode(HttpStatusCode.NotFound, await outsider.GetAsync(path).ConfigureAwait(false), "another tenant");
                AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.GetAsync(path).ConfigureAwait(false), "anonymous");
                AssertStatusCode(HttpStatusCode.NotFound, await owner.GetAsync("/api/v1/missions/msn_missing/flow").ConfigureAwait(false), "unknown mission");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "E2E Mission Flow", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<string> StageAsync(DatabaseDriver db, E2ETenantUser user, string? voyageId, string title, DutyEnum? duty, string? dependsOn, DateTime createdUtc, Action<Mission>? change)
        {
            Mission mission = new Mission { TenantId = user.TenantId, UserId = user.UserId, VoyageId = voyageId, Title = title, Duty = duty, EmployeeName = duty?.ToString(), DependsOnMissionId = dependsOn, CreatedUtc = createdUtc, Status = MissionStatusEnum.Complete };
            change?.Invoke(mission);
            return (await db.Missions.CreateAsync(mission).ConfigureAwait(false)).Id;
        }

        private static async Task OutcomeAsync(DatabaseDriver db, E2ETenantUser user, string missionId, int attempt, StageDispositionEnum disposition, string model, DateTime start, DateTime end)
        {
            await db.StageOutcomes.CreateAsync(new StageOutcome { TenantId = user.TenantId, UserId = user.UserId, MissionId = missionId, EmployeeName = "Worker", Model = model, Attempt = attempt, Disposition = disposition, StartedUtc = start, EndedUtc = end }).ConfigureAwait(false);
        }

        private static async Task UsageAsync(DatabaseDriver db, E2ETenantUser user, string missionId, string model, long input, long output, DateTime createdUtc, double cost)
        {
            await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = user.TenantId, UserId = user.UserId, Source = "mission", SourceId = missionId, Model = model, InputTokens = input, OutputTokens = output, TotalTokens = input + output, CreatedUtc = createdUtc, ReportedCost = cost, CostCurrency = "USD" }).ConfigureAwait(false);
        }

        private static async Task<MissionFlow> GetAsync(HttpClient client, string missionId)
        {
            HttpResponseMessage response = await client.GetAsync("/api/v1/missions/" + missionId + "/flow").ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, "flow of " + missionId);
            return await JsonHelper.DeserializeAsync<MissionFlow>(response).ConfigureAwait(false);
        }

        private static async Task<DatabaseDriver> OpenDatabaseAsync(E2EServerFixture fx)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            DatabaseSettings settings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") };
            DatabaseDriver db = DatabaseDriverFactory.Create(settings, quiet);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        private TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<E2EServerFixture, E2ETenantUser, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                    E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "flow-" + caseId.Replace('_', '-'), false).ConfigureAwait(false);
                    await body(fx, user).ConfigureAwait(false);
                },
                tags: new List<string> { TestTags.EndToEnd });
        }

        #endregion
    }
}
